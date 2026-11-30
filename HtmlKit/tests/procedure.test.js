const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const os = require("node:os");
const { spawnSync } = require("node:child_process");
const { pathToFileURL } = require("node:url");

/** Provides the DOM operations used by the procedure controls. */
class Element {
  constructor(type = "") {
    this.type = type;
    this.attributes = {};
    this.listeners = {};
    this.children = [];
    this.checked = false;
    this.disabled = false;
    this.hidden = false;
    this.name = "";
    this.value = "";
    this.textContent = "";
    this.classList = { add() {} };
  }
  setAttribute(name, value) { this.attributes[name] = value; }
  getAttribute(name) { return Object.hasOwn(this.attributes, name) ? this.attributes[name] : null; }
  hasAttribute(name) { return Object.hasOwn(this.attributes, name); }
  removeAttribute(name) { delete this.attributes[name]; }
  append(...children) { this.children.push(...children); }
  addEventListener(name, callback) { (this.listeners[name] ||= []).push(callback); }
  dispatch(name) { return (this.listeners[name] || []).map(listener => listener()); }
  click() { if (!this.disabled) this.dispatch("click"); }
  focus() { this.focused = true; }
}

/** Builds a minimal step with selectors matching the shipped kit. */
class Step extends Element {
  constructor(type, controls, heading = "Step") {
    super();
    this.heading = new Element();
    this.heading.textContent = heading;
    this.controls = controls;
    if (type) this.setAttribute("data-step-result", type);
  }
  querySelector(selector) {
    if (selector === "h3") return this.heading;
    if (selector === "[data-result-message]") return this.children.find(child => child.hasAttribute("data-result-message")) || null;
    if (selector === "[data-result-choice]:checked") return this.controls.find(control => control.hasAttribute("data-result-choice") && control.checked) || null;
    return this.controls.find(control => selector === `[${control.marker}]`) || null;
  }
  querySelectorAll(selector) {
    if (selector === "[data-result-choice]") return this.controls.filter(control => control.hasAttribute("data-result-choice"));
    if (selector === "input[type=radio]") return this.controls.filter(control => control.type === "radio");
    if (selector === "input[name], select[name], textarea[name]") return this.controls.filter(control => control.name);
    if (selector.startsWith("input[name]")) return this.controls.filter(control => control.name || control.hasAttribute("data-result-choice") || control.hasAttribute("data-result-reading") || control.hasAttribute("data-result-not-applicable"));
    throw new Error(`Unexpected selector: ${selector}`);
  }
}

/** Creates an input with the given marker and properties. */
function input(marker, properties = {}) {
  const control = Object.assign(new Element(), properties);
  control.marker = marker;
  control.setAttribute(marker, "");
  return control;
}

/** Loads the real browser script into an isolated test context. */
function loadKit() {
  const document = {
    readyState: "loading",
    documentElement: new Element(),
    addEventListener() {},
    querySelectorAll() { return []; },
    createElement() { return new Element(); }
  };
  const errors = [];
  const context = vm.createContext({ document, Blob, TextDecoder, URL: { createObjectURL() { return "blob:test"; }, revokeObjectURL() {} }, setTimeout(callback) { callback(); }, console: { error(...args) { errors.push(args); } } });
  vm.runInContext(fs.readFileSync(path.join(__dirname, "..", "site.js"), "utf8"), context);
  return { context, document, errors };
}

/** Builds a numeric result step with a confirmation checkbox. */
function numericStep() {
  const reading = input("data-result-reading", { type: "number", name: "reading" });
  const na = input("data-result-not-applicable", { type: "checkbox", name: "na" });
  const confirmation = input("data-step-confirm", { type: "checkbox" });
  const step = new Step("numeric", [reading, na, confirmation], "Reading");
  step.setAttribute("data-result-min", "4.9");
  step.setAttribute("data-result-max", "5.1");
  return { step, reading, na, confirmation };
}

/** Builds a manual result step with a confirmation checkbox. */
function manualStep() {
  const choices = ["pass", "fail", "not-applicable"].map(value =>
    input("data-result-choice", { type: "radio", name: "inspection", value }));
  const confirmation = input("data-step-confirm", { type: "checkbox" });
  return { step: new Step("manual", [...choices, confirmation], "Inspection"), choices, confirmation };
}

/** Builds an author-configured UTF-8 text-file verification step. */
function fileRegexStep() {
  const file = input("data-result-file", { type: "file", name: "report", files: [] });
  const confirmation = input("data-step-confirm", { type: "checkbox" });
  const step = new Step("file-regex", [file, confirmation], "Verify report");
  step.setAttribute("data-result-pattern", "^STATUS:\\s*PASS$");
  step.setAttribute("data-result-flags", "im");
  return { step, file, confirmation };
}

/** Initializes a procedure and returns its generated controls. */
function initialize(context, steps) {
  const procedure = new Element();
  procedure.querySelectorAll = () => steps;
  context.initializeProcedure(procedure);
  const controls = procedure.children.find(child => child.className === "procedure-controls");
  const find = name => controls && controls.children.find(child => child.className === name);
  return {
    procedure, controls, status: find("procedure-progress"), previous: find("procedure-previous"),
    next: find("procedure-next"), exportButton: find("procedure-export"),
    exportStatus: controls && controls.children[controls.children.length - 1]
  };
}

test("numeric results use inclusive bounds and require a finite decimal unless not applicable", () => {
  const { context } = loadKit();
  const { step, reading, na } = numericStep();
  for (const [value, expected] of [["", "incomplete"], ["NaN", "incomplete"], ["0x5", "incomplete"], ["1e999", "incomplete"], ["4.9", "pass"], ["5.1", "pass"], ["4.89", "fail"], ["5.11", "fail"]]) {
    reading.value = value;
    assert.equal(context.readProcedureResult(step), expected);
  }
  na.checked = true;
  reading.value = "";
  assert.equal(context.readProcedureResult(step), "not-applicable");
});

test("manual and numeric results gate advancement, reconfirm changes, and focus the next step", () => {
  const { context } = loadKit();
  const manual = manualStep();
  const numeric = numericStep();
  const { next, status } = initialize(context, [manual.step, numeric.step]);
  assert.equal(next.disabled, true);
  manual.confirmation.checked = true;
  manual.confirmation.dispatch("change");
  assert.equal(next.disabled, true);
  manual.choices[1].checked = true;
  manual.choices[1].dispatch("change");
  assert.equal(manual.confirmation.checked, false);
  manual.confirmation.checked = true;
  manual.confirmation.dispatch("change");
  assert.equal(next.disabled, false);
  next.click();
  assert.equal(manual.step.hidden, true);
  assert.equal(numeric.step.heading.focused, true);
  assert.equal(next.disabled, true);
  numeric.na.checked = true;
  numeric.na.dispatch("change");
  numeric.confirmation.checked = true;
  numeric.confirmation.dispatch("change");
  assert.equal(next.textContent, "Finish procedure");
  next.click();
  assert.match(status.textContent, /Procedure complete/);
  numeric.na.checked = false;
  numeric.na.dispatch("change");
  assert.equal(numeric.confirmation.checked, false);
  assert.equal(next.disabled, true);
  assert.match(status.textContent, /Step 2 of 2/);
});

test("invalid configuration leaves steps visible and reports an error", () => {
  const { context, errors } = loadKit();
  const numeric = numericStep();
  numeric.step.setAttribute("data-result-min", "6");
  const other = new Step(null, []);
  const { procedure, controls } = initialize(context, [numeric.step, other]);
  assert.equal(controls, undefined);
  assert.equal(numeric.step.hidden, false);
  assert.equal(other.hidden, false);
  assert.match(procedure.children[0].textContent, /controls unavailable/);
  assert.equal(errors.length, 1);
});

test("CSV includes incomplete results, confirmations, named fields and escaped spreadsheet text", () => {
  const { context } = loadKit();
  const numeric = numericStep();
  const field = input("data-extra", { type: "text", name: "notes", value: '=SUM(1,2)\n"quoted"' });
  numeric.step.controls.push(field);
  const csv = context.procedureCsv([numeric.step]);
  assert.match(csv, /"step","",""/);
  assert.match(csv, /"result","result","incomplete"/);
  assert.match(csv, /"confirmation","confirmed","no"/);
  assert.ok(csv.includes(`"'=SUM(1,2)\n""quoted"""`));
  assert.equal(context.procedureCsvCell("\ttext"), `"'\\ttext"`.replace("\\t", "\t"));
  assert.equal(context.procedureCsvCell(" -2"), `"' -2"`);
});

test("separate procedures keep gates independent and exports occur only on request", () => {
  const { context } = loadKit();
  const one = manualStep();
  const two = numericStep();
  const first = initialize(context, [one.step, new Step(null, [])]);
  const second = initialize(context, [two.step, new Step(null, [])]);
  let downloads = 0;
  context.URL.createObjectURL = () => { downloads++; return "blob:test"; };
  one.choices[0].checked = true;
  one.choices[0].dispatch("change");
  one.confirmation.checked = true;
  one.confirmation.dispatch("change");
  assert.equal(first.next.disabled, false);
  assert.equal(second.next.disabled, true);
  assert.equal(downloads, 0);
  first.exportButton.click();
  assert.equal(downloads, 1);
});

test("download failures are visible and do not claim success", () => {
  const { context, errors } = loadKit();
  const first = new Step(null, []);
  const second = new Step(null, []);
  const { exportButton, exportStatus } = initialize(context, [first, second]);
  context.URL.createObjectURL = () => { throw new Error("unavailable"); };
  exportButton.click();
  assert.match(exportStatus.textContent, /Could not download/);
  assert.equal(errors.length, 1);
});

test("legacy steps still advance and edits after finish clear confirmation", () => {
  const { context } = loadKit();
  const field = input("data-field", { type: "text", name: "reference" });
  const confirmation = input("data-step-confirm", { type: "checkbox" });
  const first = new Step(null, []);
  const last = new Step(null, [field, confirmation]);
  const { next, status } = initialize(context, [first, last]);
  next.click();
  confirmation.checked = true;
  confirmation.dispatch("change");
  next.click();
  assert.match(status.textContent, /Procedure complete/);
  field.value = "changed";
  field.dispatch("input");
  assert.equal(confirmation.checked, false);
  assert.equal(next.disabled, true);
  assert.match(status.textContent, /Step 2 of 2/);
});

test("reviewing completed steps preserves completion until an edit and keeps later results", () => {
  const { context } = loadKit();
  const manual = manualStep();
  const numeric = numericStep();
  const field = input("data-field", { type: "text", name: "reference", value: "original" });
  const confirmation = input("data-step-confirm", { type: "checkbox" });
  const last = new Step(null, [field, confirmation], "Record");
  const { previous, next, status } = initialize(context, [manual.step, numeric.step, last]);
  assert.equal(previous.disabled, true);
  previous.click();
  assert.equal(manual.step.hidden, false);
  manual.choices[0].checked = true;
  manual.choices[0].dispatch("change");
  manual.confirmation.checked = true;
  manual.confirmation.dispatch("change");
  next.click();
  numeric.reading.value = "5";
  numeric.reading.dispatch("input");
  numeric.confirmation.checked = true;
  numeric.confirmation.dispatch("change");
  next.click();
  confirmation.checked = true;
  confirmation.dispatch("change");
  next.click();
  assert.match(status.textContent, /Procedure complete/);

  previous.click();
  assert.equal(numeric.step.heading.focused, true);
  assert.equal(numeric.confirmation.checked, true);
  next.click();
  assert.equal(next.disabled, true);
  assert.match(status.textContent, /Procedure complete/);
  previous.click();
  previous.click();
  assert.equal(previous.disabled, true);
  assert.equal(manual.step.heading.focused, true);
  manual.choices[0].checked = false;
  manual.choices[1].checked = true;
  manual.choices[1].dispatch("change");
  assert.equal(manual.confirmation.checked, false);
  assert.equal(next.disabled, true);
  assert.equal(numeric.reading.value, "5");
  assert.equal(numeric.confirmation.checked, true);
  assert.equal(confirmation.checked, true);
  manual.confirmation.checked = true;
  manual.confirmation.dispatch("change");
  next.click();
  next.click();
  assert.equal(next.textContent, "Finish procedure");
  next.click();
  assert.match(status.textContent, /Procedure complete/);
});

test("editing an earlier ordinary field after completion clears only its confirmation", () => {
  const { context } = loadKit();
  const field = input("data-field", { type: "text", name: "reference", value: "before" });
  const firstConfirmation = input("data-step-confirm", { type: "checkbox", checked: true });
  const lastConfirmation = input("data-step-confirm", { type: "checkbox", checked: true });
  const first = new Step(null, [field, firstConfirmation]);
  const last = new Step(null, [lastConfirmation]);
  const { previous, next, status } = initialize(context, [first, last]);
  next.click();
  next.click();
  previous.click();
  field.value = "after";
  field.dispatch("input");
  assert.equal(firstConfirmation.checked, false);
  assert.equal(lastConfirmation.checked, true);
  assert.equal(next.disabled, true);
  assert.match(status.textContent, /Step 1 of 2/);
});

test("single-step procedures validate, gate completion and export independently", () => {
  const { context, errors } = loadKit();
  const numeric = numericStep();
  const { previous, next, exportButton, status } = initialize(context, [numeric.step]);
  assert.equal(previous, undefined);
  assert.equal(next.disabled, true);
  assert.match(status.textContent, /Step 1 of 1/);
  numeric.reading.value = "5";
  numeric.reading.dispatch("input");
  numeric.confirmation.checked = true;
  numeric.confirmation.dispatch("change");
  next.click();
  assert.match(status.textContent, /Procedure complete/);
  let downloads = 0;
  context.URL.createObjectURL = () => { downloads++; return "blob:test"; };
  exportButton.click();
  assert.equal(downloads, 1);
  numeric.reading.value = "4.8";
  numeric.reading.dispatch("input");
  assert.equal(numeric.confirmation.checked, false);
  assert.equal(next.disabled, true);
  assert.match(status.textContent, /Step 1 of 1/);

  const invalid = numericStep();
  invalid.step.setAttribute("data-result-min", "invalid");
  const result = initialize(context, [invalid.step]);
  assert.equal(result.controls, undefined);
  assert.equal(invalid.step.hidden, false);
  assert.match(result.procedure.children[0].textContent, /controls unavailable/);
  assert.equal(errors.length, 1);
  assert.equal(initialize(context, []).controls, undefined);
});

test("author regex validation rejects malformed and high-risk expressions", () => {
  const { context } = loadKit();
  assert.equal(context.validateProcedureRegex("^STATUS:\\s*PASS$", "im"), null);
  assert.equal(context.validateProcedureRegex("(?:OK)+", ""), null);
  assert.match(context.validateProcedureRegex("*", ""), /not a valid regular expression/);
  assert.match(context.validateProcedureRegex("(a+)+", ""), /cannot repeat groups/);
  assert.match(context.validateProcedureRegex("(a|aa)+", ""), /cannot repeat groups/);
  assert.match(context.validateProcedureRegex("(a)\\1", ""), /backreferences/);
  assert.match(context.validateProcedureRegex("pass", "g"), /flags may use/);
});

test("text-file verification gates on a local UTF-8 regex match and exports only the result", async () => {
  const { context } = loadKit();
  const { step, file, confirmation } = fileRegexStep();
  const { next } = initialize(context, [step]);
  assert.equal(next.disabled, true);

  file.files = [{
    name: "private-report.txt",
    async arrayBuffer() {
      return new TextEncoder().encode("header\nSTATUS: PASS\nfooter").buffer;
    }
  }];
  await Promise.all(file.dispatch("change"));
  assert.equal(context.readProcedureResult(step), "pass");
  assert.equal(next.disabled, true);
  confirmation.checked = true;
  confirmation.dispatch("change");
  assert.equal(next.disabled, false);

  file.files = [{
    name: "private-report.txt",
    async arrayBuffer() {
      return new TextEncoder().encode("STATUS: FAIL").buffer;
    }
  }];
  await Promise.all(file.dispatch("change"));
  assert.equal(confirmation.checked, false);
  assert.equal(context.readProcedureResult(step), "fail");
  assert.equal(next.disabled, true);
  const csv = context.procedureCsv([step]);
  assert.match(csv, /"result","result","fail"/);
  assert.doesNotMatch(csv, /private-report|STATUS: FAIL/);
});

test("missing and invalid UTF-8 files stay incomplete and report an explicit message", async () => {
  const { context, errors } = loadKit();
  const { step, file } = fileRegexStep();
  const { next } = initialize(context, [step]);

  file.files = [{ async arrayBuffer() { return new Uint8Array([0xc3, 0x28]).buffer; } }];
  await Promise.all(file.dispatch("change"));
  assert.equal(context.readProcedureResult(step), "incomplete");
  assert.equal(next.disabled, true);
  assert.match(step.children[0].textContent, /valid UTF-8 text/);
  assert.equal(errors.length, 1);

  file.files = [];
  await Promise.all(file.dispatch("change"));
  assert.equal(context.readProcedureResult(step), "incomplete");
  assert.match(step.children[0].textContent, /Choose a UTF-8 text file/);
});

test("invalid text-file regex configuration leaves all steps visible", () => {
  const { context } = loadKit();
  const { step } = fileRegexStep();
  step.setAttribute("data-result-pattern", "(a+)+");
  const { procedure, controls } = initialize(context, [step]);
  assert.equal(controls, undefined);
  assert.equal(step.hidden, false);
  assert.match(procedure.children[0].textContent, /cannot repeat groups/);
});

test("code-copy enhancement reports success and failure without hiding the sample", async () => {
  const { context, document, errors } = loadKit();
  const button = new Element("button");
  button.hidden = true;
  const code = new Element();
  code.textContent = "<status> & ready";
  const status = new Element();
  button.parentElement = {
    querySelector(selector) {
      return selector === "[data-code-copy-source]" ? code : selector === "[data-copy-status]" ? status : null;
    }
  };
  document.querySelectorAll = () => [button];
  context.initializeCodeCopy();
  assert.equal(button.hidden, true);
  let copied = "";
  context.navigator = { clipboard: { async writeText(value) { copied = value; } } };
  context.initializeCodeCopy();
  assert.equal(button.hidden, false);
  await Promise.all(button.dispatch("click"));
  assert.equal(copied, "<status> & ready");
  assert.equal(status.textContent, "Code copied to clipboard.");

  context.navigator.clipboard.writeText = async () => { throw new Error("denied"); };
  await Promise.all(button.dispatch("click"));
  assert.match(status.textContent, /Copy failed/);
  assert.equal(errors.length, 1);
});

const edge = process.platform === "win32" && [
  process.env["ProgramFiles(x86)"], process.env.ProgramFiles
].filter(Boolean).map(directory => path.join(directory, "Microsoft", "Edge", "Application", "msedge.exe"))
  .find(candidate => fs.existsSync(candidate));
const pdfTextAvailable = !spawnSync("pdftotext", ["-v"]).error;

test("print output reveals authored and generated steps without controls", { skip: !edge || !pdfTextAvailable }, () => {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), "html-kit-print-"));
  try {
    const source = path.join(directory, "fixture.html");
    const output = path.join(directory, "fixture.pdf");
    const css = pathToFileURL(path.join(__dirname, "..", "site.css")).href;
    const script = pathToFileURL(path.join(__dirname, "..", "site.js")).href;
    fs.writeFileSync(source, `<!doctype html><html><head><link rel="stylesheet" href="${css}">
<script defer src="${script}"></script></head><body>
<section data-procedure><ol><li data-procedure-step><h3>Authored first</h3></li>
<li data-procedure-step><h3>Authored second</h3></li></ol></section>
<section data-procedure><ol><li class="procedure-step" data-procedure-step><h3>Generated first</h3></li>
<li class="procedure-step" data-procedure-step><h3>Generated second</h3></li></ol></section>
<script>window.addEventListener("load", () => {
  document.body.append(document.createTextNode(
    document.querySelectorAll(".procedure-controls").length === 2 &&
    document.querySelectorAll("[data-procedure-step][hidden]").length === 2
      ? "Enhancement initialized" : "Enhancement failed"));
});</script></body></html>`);
    const print = spawnSync(edge, [
      "--headless", "--disable-gpu", "--disable-background-networking", "--no-pdf-header-footer",
      `--user-data-dir=${path.join(directory, "profile")}`, `--print-to-pdf=${output}`, pathToFileURL(source).href
    ], { encoding: "utf8", timeout: 30000 });
    assert.equal(print.status, 0, print.stderr || String(print.error));
    const text = spawnSync("pdftotext", [output, "-"], { encoding: "utf8", timeout: 30000 });
    assert.equal(text.status, 0, text.stderr || String(text.error));
    for (const expected of ["Enhancement initialized", "Authored first", "Authored second", "Generated first", "Generated second"])
      assert.ok(text.stdout.includes(expected), `Missing printed text: ${expected}`);
    assert.doesNotMatch(text.stdout, /Previous step|Next step|Download CSV record/);
  } finally {
    fs.rmSync(directory, { recursive: true, force: true });
  }
});
