// Small helpers for the log in and sign up pages.

// The eye button: shows or hides the password next to it.
function togglePassword(button) {
    const input = button.parentElement.querySelector("input");
    const show = input.type === "password";
    input.type = show ? "text" : "password";
    button.setAttribute("aria-label", show ? "Hide password" : "Show password");
    button.firstElementChild.className = show ? "bi bi-eye-slash" : "bi bi-eye";
}

// The strength bar: one part lights up for each rule the password respects.
// It is only a visual help. Identity checks the real rules on the server.
function showStrength(input) {
    const value = input.value;
    const rules = [value.length >= 8, /[a-z]/.test(value) && /[A-Z]/.test(value), /[0-9]/.test(value), /[^A-Za-z0-9]/.test(value)];
    const score = rules.filter(Boolean).length;
    document.querySelectorAll(".strength span").forEach((part, i) => part.classList.toggle("on", i < score));
}
