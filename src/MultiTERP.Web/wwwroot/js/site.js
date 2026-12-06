// Toggle page checkboxes when their module is disabled.
document.addEventListener('change', function (event) {
    const input = event.target;
    if (!(input instanceof HTMLInputElement)) return;
    if (!input.matches('[data-module-toggle]')) return;

    const moduleKey = input.value;
    const container = input.closest('[data-module]');
    if (!container) return;

    container.querySelectorAll('[data-page-checkbox]').forEach(function (checkbox) {
        checkbox.disabled = !input.checked;
        if (!input.checked) checkbox.checked = false;
    });
});

// Ask before destructive POST forms.
document.addEventListener('submit', function (event) {
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) return;
    if (!form.matches('[data-confirm]')) return;
    const message = form.getAttribute('data-confirm') || 'Are you sure?';
    if (!window.confirm(message)) event.preventDefault();
});
