/** Parses a finite decimal value without accepting blank or non-decimal input. */
function parseProcedureNumber(value) {
  const text = value.trim();
  if (!/^[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?$/.test(text))
    return null;
  const number = Number(text);
  return Number.isFinite(number) ? number : null;
}

/** Rejects malformed or commonly catastrophic author-supplied regex patterns. */
function validateProcedureRegex(pattern, flags) {
  if (/[^imsu]/.test(flags) || new Set(flags).size !== flags.length)
    return "Text-match flags may use i, m, s, and u once each.";

  const groups = [];
  let inCharacterClass = false;
  let escaped = false;
  for (let index = 0; index < pattern.length; index++) {
    const character = pattern[index];
    if (escaped) {
      if (/[1-9]/.test(character) || character === "k")
        return "Text-match patterns cannot use backreferences.";
      escaped = false;
      continue;
    }
    if (character === "\\") {
      escaped = true;
      continue;
    }
    if (character === "[" && !inCharacterClass) {
      inCharacterClass = true;
      continue;
    }
    if (character === "]" && inCharacterClass) {
      inCharacterClass = false;
      continue;
    }
    if (inCharacterClass)
      continue;
    if (character === "(") {
      if (pattern[index + 1] === "?") {
        if (pattern[index + 2] !== ":")
          return "Text-match patterns cannot use lookarounds or special groups.";
        index += 2;
      }
      if (groups.length > 0)
        groups[groups.length - 1].complex = true;
      groups.push({ complex: false });
    } else if (character === "|" || /[*+?{]/.test(character)) {
      groups.forEach(group => { group.complex = true; });
    } else if (character === ")") {
      const group = groups.pop();
      if (!group)
        return "Text-match pattern has an unmatched closing parenthesis.";
      if (/[*+?{]/.test(pattern[index + 1] || "") && group.complex)
        return "Text-match patterns cannot repeat groups containing alternation or repetition.";
    }
  }
  if (escaped || inCharacterClass || groups.length > 0)
    return "Text-match pattern has an incomplete escape, character class, or group.";

  try {
    new RegExp(pattern, flags);
  } catch {
    return "Text-match pattern or flags are not a valid regular expression.";
  }
  return null;
}

/** Reads and matches a selected file entirely within a disposable worker. */
function procedureFileWorker() {
  self.onmessage = async event => {
    let bytes;
    try {
      bytes = await event.data.file.arrayBuffer();
    } catch {
      self.postMessage("file-error");
      return;
    }
    let text;
    try {
      text = new TextDecoder("utf-8", { fatal: true }).decode(bytes);
    } catch {
      self.postMessage("invalid-utf8");
      return;
    }
    try {
      self.postMessage(new RegExp(event.data.pattern, event.data.flags).test(text) ? "pass" : "fail");
    } catch {
      self.postMessage("file-error");
    }
  };
  self.postMessage("ready");
}

/** Validates the optional author-supplied result controls before hiding steps. */
function validateProcedureStep(step) {
  if (!step.querySelector("h3"))
    return "Each procedure step needs an h3 heading.";
  const type = step.getAttribute("data-step-result");
  if (type === null)
    return null;
  if (type === "manual") {
    const choices = Array.from(step.querySelectorAll("[data-result-choice]"));
    const names = new Set(choices.map(choice => choice.name));
    const values = choices.map(choice => choice.value);
    if (choices.length !== 3 || names.size !== 1 || !choices[0].name ||
        choices.some(choice => choice.type !== "radio") ||
        !["pass", "fail", "not-applicable"].every(value => values.includes(value)))
      return "Manual results require one named radio group with pass, fail, and not-applicable choices.";
    return null;
  }
  if (type === "numeric") {
    const reading = step.querySelector("[data-result-reading]");
    const notApplicable = step.querySelector("[data-result-not-applicable]");
    const minText = step.getAttribute("data-result-min");
    const maxText = step.getAttribute("data-result-max");
    const min = minText === null ? null : parseProcedureNumber(minText);
    const max = maxText === null ? null : parseProcedureNumber(maxText);
    if (!reading || !["number", "text"].includes(reading.type) ||
        !notApplicable || notApplicable.type !== "checkbox" ||
        min === null || max === null || min > max)
      return "Numeric results require a reading, a not-applicable checkbox, and valid inclusive bounds.";
    return null;
  }
  if (type === "file-regex") {
    const file = step.querySelector("[data-result-file]");
    const pattern = step.getAttribute("data-result-pattern");
    const flags = step.getAttribute("data-result-flags");
    const timeout = step.getAttribute("data-result-timeout-seconds");
    if (!file || file.type !== "file" || pattern === null || flags === null)
      return "Text-file results require a file input, regular-expression pattern, and flags.";
    if (timeout !== null && (!/^[0-9]+$/.test(timeout) || Number(timeout) < 1 || Number(timeout) > 2147483))
      return "Text-file timeout must be a whole number of seconds from 1 to 2147483.";
    return validateProcedureRegex(pattern, flags);
  }
  return `Unknown procedure result type: ${type}.`;
}

/** Evaluates one optional result without inferring an overall procedure verdict. */
function readProcedureResult(step) {
  const type = step.getAttribute("data-step-result");
  if (type === null)
    return null;
  if (type === "manual") {
    const selected = step.querySelector("[data-result-choice]:checked");
    return selected ? selected.value : "incomplete";
  }
  if (type === "file-regex") {
    const result = step.getAttribute("data-file-result");
    return result === "pass" || result === "fail" ? result : "incomplete";
  }
  if (step.querySelector("[data-result-not-applicable]").checked)
    return "not-applicable";
  const reading = parseProcedureNumber(step.querySelector("[data-result-reading]").value);
  if (reading === null)
    return "incomplete";
  const min = parseProcedureNumber(step.getAttribute("data-result-min"));
  const max = parseProcedureNumber(step.getAttribute("data-result-max"));
  return reading >= min && reading <= max ? "pass" : "fail";
}

/** Formats untrusted text as a CSV cell safe to open in common spreadsheets. */
function procedureCsvCell(value) {
  let text = String(value);
  if (/^[\s\u0000-\u001f]*[=+\-@]/.test(text) || /^[^\S\r\n]*[\t\r\n]/.test(text))
    text = "'" + text;
  return `"${text.replace(/"/g, '""')}"`;
}

/** Serializes step states and named controls, including incomplete steps. */
function procedureCsv(steps) {
  const rows = [["step", "heading", "kind", "field", "value"]];
  steps.forEach((step, index) => {
    const heading = step.querySelector("h3").textContent.trim();
    const add = (kind, field, value) => rows.push([index + 1, heading, kind, field, value]);
    add("step", "", "");
    const result = readProcedureResult(step);
    if (result !== null)
      add("result", "result", result);
    const confirmation = step.querySelector("[data-step-confirm]");
    if (confirmation)
      add("confirmation", "confirmed", confirmation.checked ? "yes" : "no");
    const seenRadioNames = new Set();
    step.querySelectorAll("input[name], select[name], textarea[name]").forEach(control => {
      if (control.disabled || ["button", "submit", "reset", "file"].includes(control.type))
        return;
      if (control.type === "radio") {
        if (seenRadioNames.has(control.name))
          return;
        seenRadioNames.add(control.name);
        const selected = Array.from(step.querySelectorAll("input[type=radio]"))
          .find(item => item.name === control.name && item.checked);
        add("field", control.name, selected ? selected.value : "");
      } else if (control.type === "checkbox") {
        add("field", control.name, control.checked ? "yes" : "no");
      } else if (control.multiple && control.options) {
        const selected = Array.from(control.options).filter(option => option.selected);
        if (selected.length === 0)
          add("field", control.name, "");
        else
          selected.forEach(option => add("field", control.name, option.value));
      } else {
        add("field", control.name, control.value);
      }
    });
  });
  return rows.map(row => row.map(procedureCsvCell).join(",")).join("\r\n") + "\r\n";
}

/** Downloads a user-requested record without storing or transmitting it. */
function downloadProcedureCsv(steps, status) {
  let url;
  try {
    const blob = new Blob([procedureCsv(steps)], { type: "text/csv;charset=utf-8" });
    url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = "procedure-record.csv";
    link.click();
    status.textContent = "Procedure record download started.";
  } catch (error) {
    status.textContent = "Could not download the procedure record.";
    console.error("Could not download the procedure record.", error);
  } finally {
    if (url)
      setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
}

/** Updates the status and confirmation state for the currently visible step. */
function updateProcedureControls(steps, position, button, previous, status, completed) {
  const step = steps[position];
  const confirmation = step.querySelector("[data-step-confirm]");
  const result = readProcedureResult(step);
  const message = step.querySelector("[data-result-message]");

  if (message) {
    if (step.getAttribute("data-step-result") === "file-regex") {
      const fileResult = step.getAttribute("data-file-result");
      message.textContent = fileResult === "pass" ? "Required text was found." :
        fileResult === "fail" ? "Required text was not found." :
        fileResult === "file-error" ? "Could not verify the selected file." :
        fileResult === "invalid-utf8" ? "The selected file is not valid UTF-8 text." :
        fileResult === "unsupported" ? "File verification is unavailable: this browser cannot start a local worker." :
        fileResult === "cancelled" ? "File verification cancelled. Choose a file to retry." :
        fileResult === "timeout" ? `File verification timed out after ${Number(step.getAttribute("data-result-timeout-seconds") || 60)} seconds. Choose a file to retry.` :
        fileResult === "checking" ? "Checking the selected UTF-8 text file." :
        "Choose a UTF-8 text file to verify.";
    } else {
      message.textContent = `Result: ${result === "not-applicable" ? "not applicable" : result}`;
    }
  }
  if (previous)
    previous.disabled = position === 0;
  const finished = completed && position === steps.length - 1;
  button.disabled = finished || (confirmation !== null && !confirmation.checked) || result === "incomplete";
  button.textContent = finished ? "Procedure complete" : position === steps.length - 1 ? "Finish procedure" : "Next step";
  status.textContent = finished ? `Procedure complete. All ${steps.length} steps finished.` :
    `Step ${position + 1} of ${steps.length}: ${step.querySelector("h3").textContent}`;
}

/** Shows one procedure step and optionally moves keyboard focus to its heading. */
function showProcedureStep(steps, position, button, previous, status, completed, moveFocus) {
  steps.forEach((step, index) => {
    step.hidden = index !== position;
  });
  updateProcedureControls(steps, position, button, previous, status, completed);
  if (moveFocus)
    steps[position].querySelector("h3").focus();
}

/** Adds sequential controls while leaving every step visible until enhancement succeeds. */
function initializeProcedure(procedure) {
  const steps = Array.from(procedure.querySelectorAll("[data-procedure-step]"));
  if (steps.length === 0)
    return;

  const error = steps.map(validateProcedureStep).find(message => message !== null);
  if (error) {
    const message = document.createElement("p");
    message.setAttribute("role", "alert");
    message.textContent = `Procedure controls unavailable: ${error}`;
    procedure.append(message);
    console.error(message.textContent);
    return;
  }

  const controls = document.createElement("div");
  controls.className = "procedure-controls";

  const status = document.createElement("p");
  status.className = "procedure-progress";
  status.setAttribute("role", "status");
  status.setAttribute("aria-live", "polite");
  status.setAttribute("aria-atomic", "true");

  const button = document.createElement("button");
  button.type = "button";
  button.className = "procedure-next";
  let completed = false;
  let previous = null;
  if (steps.length > 1) {
    previous = document.createElement("button");
    previous.type = "button";
    previous.className = "procedure-previous";
    previous.textContent = "Previous step";
    previous.addEventListener("click", () => {
      const position = steps.findIndex(step => !step.hidden);
      if (position > 0)
        showProcedureStep(steps, position - 1, button, previous, status, completed, true);
    });
  }
  button.addEventListener("click", () => {
    const position = steps.findIndex(step => !step.hidden);
    if (position < 0 || button.disabled)
      return;

    if (position === steps.length - 1) {
      completed = true;
      updateProcedureControls(steps, position, button, previous, status, completed);
      return;
    }

    showProcedureStep(steps, position + 1, button, previous, status, completed, true);
  });

  const exportButton = document.createElement("button");
  exportButton.type = "button";
  exportButton.className = "procedure-export";
  exportButton.textContent = "Download CSV record";
  const exportStatus = document.createElement("span");
  exportStatus.setAttribute("role", "status");
  exportStatus.setAttribute("aria-live", "polite");
  exportButton.addEventListener("click", () => downloadProcedureCsv(steps, exportStatus));

  steps.forEach((step, index) => {
    if (step.hasAttribute("data-step-result")) {
      const message = document.createElement("p");
      message.setAttribute("data-result-message", "");
      message.setAttribute("role", "status");
      message.setAttribute("aria-live", "polite");
      step.append(message);
    }
    const confirmation = step.querySelector("[data-step-confirm]");
    const fileInput = step.querySelector("[data-result-file]");
    if (fileInput && step.getAttribute("data-step-result") === "file-regex") {
      let selectionVersion = 0;
      let active = null;
      const cancel = document.createElement("button");
      cancel.type = "button";
      cancel.className = "procedure-file-cancel";
      cancel.textContent = "Cancel file verification";
      cancel.hidden = true;
      step.append(cancel);

      /** Stops the active worker and releases its timer and local script URL. */
      const stop = () => {
        if (!active)
          return;
        clearTimeout(active.timer);
        active.worker.terminate();
        URL.revokeObjectURL(active.url);
        active = null;
        cancel.hidden = true;
      };
      /** Applies a result only to the selection that started the worker. */
      const finish = (version, result) => {
        if (version !== selectionVersion || !active)
          return;
        stop();
        step.setAttribute("data-file-result", result);
        if (result !== "pass" && result !== "fail")
          fileInput.value = "";
        if (!step.hidden)
          updateProcedureControls(steps, index, button, previous, status, completed);
      };
      cancel.addEventListener("click", () => finish(selectionVersion, "cancelled"));
      fileInput.addEventListener("change", () => {
        stop();
        const version = ++selectionVersion;
        const file = fileInput.files && fileInput.files[0];
        step.setAttribute("data-file-result", file ? "checking" : "missing");
        if (confirmation)
          confirmation.checked = false;
        completed = false;
        if (!step.hidden)
          updateProcedureControls(steps, index, button, previous, status, completed);
        if (!file)
          return;

        let url;
        try {
          url = URL.createObjectURL(new Blob([`(${procedureFileWorker.toString()})()`], { type: "text/javascript" }));
          const worker = new Worker(url);
          active = { worker, url, timer: null };
          cancel.hidden = false;
          let ready = false;
          worker.onmessage = event => {
            if (version !== selectionVersion || !active || active.worker !== worker)
              return;
            if (event.data === "ready" && !ready) {
              ready = true;
              try {
                worker.postMessage({ file, pattern: step.getAttribute("data-result-pattern"), flags: step.getAttribute("data-result-flags") });
              } catch {
                finish(version, "file-error");
              }
            } else if (ready && ["pass", "fail", "invalid-utf8", "file-error"].includes(event.data)) {
              finish(version, event.data);
            } else {
              finish(version, "file-error");
            }
          };
          worker.onerror = event => {
            event.preventDefault();
            finish(version, ready ? "file-error" : "unsupported");
          };
          worker.onmessageerror = () => finish(version, "file-error");
          const seconds = Number(step.getAttribute("data-result-timeout-seconds") || 60);
          active.timer = setTimeout(() => finish(version, "timeout"), seconds * 1000);
        } catch (error) {
          if (active)
            stop();
          else if (url)
            URL.revokeObjectURL(url);
          step.setAttribute("data-file-result", "unsupported");
          fileInput.value = "";
          if (!step.hidden)
            updateProcedureControls(steps, index, button, previous, status, completed);
        }
      });
    }
    if (confirmation !== null)
      confirmation.addEventListener("change", () => {
        completed = false;
        if (!step.hidden)
          updateProcedureControls(steps, index, button, previous, status, completed);
      });
    step.querySelectorAll("input[name], select[name], textarea[name], [data-result-choice], [data-result-reading], [data-result-not-applicable]")
      .forEach(control => {
        if (control === confirmation)
          return;
        const changed = () => {
          const resultChanged = control.hasAttribute("data-result-choice") ||
            control.hasAttribute("data-result-reading") ||
            control.hasAttribute("data-result-not-applicable");
          if (confirmation && (resultChanged || completed))
            confirmation.checked = false;
          completed = false;
          if (!step.hidden)
            updateProcedureControls(steps, index, button, previous, status, completed);
        };
        control.addEventListener("input", changed);
        control.addEventListener("change", changed);
      });
  });

  controls.append(status);
  if (previous)
    controls.append(previous);
  controls.append(button, exportButton, exportStatus);
  procedure.append(controls);
  procedure.classList.add("procedure-enhanced");
  showProcedureStep(steps, 0, button, previous, status, completed, false);
}

/** Initializes procedures after the page body is available. */
function initializeProcedures() {
  document.querySelectorAll("[data-procedure]").forEach(initializeProcedure);
}

/** Exposes copy controls only when local clipboard enhancement is available. */
function initializeCodeCopy() {
  if (typeof navigator === "undefined" || !navigator.clipboard ||
      typeof navigator.clipboard.writeText !== "function")
    return;

  document.querySelectorAll("[data-copy-code]").forEach(button => {
    const block = button.parentElement;
    const code = block && block.querySelector("[data-code-copy-source]");
    const status = block && block.querySelector("[data-copy-status]");
    if (!code || !status)
      return;

    button.hidden = false;
    button.addEventListener("click", async () => {
      try {
        await navigator.clipboard.writeText(code.textContent);
        status.textContent = "Code copied to clipboard.";
      } catch (error) {
        status.textContent = "Copy failed. Select and copy the code manually.";
        console.error("Could not copy the code block.", error);
      }
    });
  });
}

/** Starts independent progressive enhancements after the document is ready. */
function initializePageEnhancements() {
  initializeProcedures();
  initializeCodeCopy();
}

// The page is fully usable without JavaScript; only hide steps after controls initialize.
document.documentElement.classList.add("js");
if (document.readyState === "loading")
  document.addEventListener("DOMContentLoaded", initializePageEnhancements);
else
  initializePageEnhancements();
