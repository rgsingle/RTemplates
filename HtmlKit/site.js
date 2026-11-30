/** Updates the status and confirmation state for the currently visible step. */
function updateProcedureControls(steps, position, button, status) {
  const step = steps[position];
  const confirmation = step.querySelector("[data-step-confirm]");

  button.disabled = confirmation !== null && !confirmation.checked;
  button.textContent = position === steps.length - 1 ? "Finish procedure" : "Next step";
  status.textContent = `Step ${position + 1} of ${steps.length}: ${step.querySelector("h3").textContent}`;
}

/** Shows one procedure step and optionally moves keyboard focus to its heading. */
function showProcedureStep(steps, position, button, status, moveFocus) {
  steps.forEach((step, index) => {
    step.hidden = index !== position;
  });
  updateProcedureControls(steps, position, button, status);
  if (moveFocus)
    steps[position].querySelector("h3").focus();
}

/** Adds sequential controls while leaving every step visible until enhancement succeeds. */
function initializeProcedure(procedure) {
  const steps = Array.from(procedure.querySelectorAll("[data-procedure-step]"));
  if (steps.length < 2)
    return;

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
  button.addEventListener("click", () => {
    const position = steps.findIndex(step => !step.hidden);
    if (position < 0 || button.disabled)
      return;

    if (position === steps.length - 1) {
      status.textContent = `Procedure complete. All ${steps.length} steps finished.`;
      button.textContent = "Procedure complete";
      button.disabled = true;
      return;
    }

    showProcedureStep(steps, position + 1, button, status, true);
  });

  steps.forEach((step, index) => {
    const confirmation = step.querySelector("[data-step-confirm]");
    if (confirmation !== null)
      confirmation.addEventListener("change", () => {
        if (!step.hidden)
          updateProcedureControls(steps, index, button, status);
      });
  });

  controls.append(status, button);
  procedure.append(controls);
  procedure.classList.add("procedure-enhanced");
  showProcedureStep(steps, 0, button, status, false);
}

/** Initializes procedures after the shell's inline script can see the page body. */
function initializeProcedures() {
  document.querySelectorAll("[data-procedure]").forEach(initializeProcedure);
}

// The page is fully usable without JavaScript; only hide steps after controls initialize.
document.documentElement.classList.add("js");
if (document.readyState === "loading")
  document.addEventListener("DOMContentLoaded", initializeProcedures);
else
  initializeProcedures();
