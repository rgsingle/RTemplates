/** Parses a finite decimal value without accepting blank or non-decimal input. */
function parseProcedureNumber(value) {
  const text = value.trim();
  if (!/^[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?$/.test(text))
    return null;
  const number = Number(text);
  return Number.isFinite(number) ? number : null;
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

  if (message)
    message.textContent = `Result: ${result === "not-applicable" ? "not applicable" : result}`;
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

// The page is fully usable without JavaScript; only hide steps after controls initialize.
document.documentElement.classList.add("js");
if (document.readyState === "loading")
  document.addEventListener("DOMContentLoaded", initializeProcedures);
else
  initializeProcedures();
