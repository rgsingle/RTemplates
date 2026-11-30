const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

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
  append(...children) { this.children.push(...children); }
  addEventListener(name, callback) { (this.listeners[name] ||= []).push(callback); }
  dispatch(name) { for (const listener of this.listeners[name] || []) listener(); }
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
    createElement() { return new Element(); }
  };
  const errors = [];
  const context = vm.createContext({ document, Blob, URL: { createObjectURL() { return "blob:test"; }, revokeObjectURL() {} }, setTimeout(callback) { callback(); }, console: { error(...args) { errors.push(args); } } });
  vm.runInContext(fs.readFileSync(path.join(__dirname, "..", "site.js"), "utf8"), context);
  return { context, errors };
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

/** Initializes a procedure and returns its generated controls. */
function initialize(context, steps) {
  const procedure = new Element();
  procedure.querySelectorAll = () => steps;
  context.initializeProcedure(procedure);
  const controls = procedure.children.find(child => child.className === "procedure-controls");
  return { procedure, controls, status: controls && controls.children[0], next: controls && controls.children[1], exportButton: controls && controls.children[2] };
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
  const { controls, exportButton } = initialize(context, [first, second]);
  context.URL.createObjectURL = () => { throw new Error("unavailable"); };
  exportButton.click();
  assert.match(controls.children[3].textContent, /Could not download/);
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
