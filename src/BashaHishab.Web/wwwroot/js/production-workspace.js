// Progressive enhancement for real MVC forms. Native POSTs retain antiforgery,
// command identities, concurrency versions and the clicked submitter's name/value.
(() => {
    'use strict';
    const workspace = document.querySelector('.workspace-content, .account-content');
    if (!workspace) return;
    let pending = new WeakSet();
    const accepted = new WeakSet();
    const forms = [...workspace.querySelectorAll('form')];
    let submitting = false;
    const dirtyForms = new Set();
    forms.filter(form => form.hasAttribute('data-unsaved-form')).forEach(form => {
        form.addEventListener('input', () => dirtyForms.add(form));
        form.addEventListener('change', () => dirtyForms.add(form));
    });
    window.addEventListener('beforeunload', event => {
        if (!submitting && dirtyForms.size) { event.preventDefault(); event.returnValue = ''; }
    });
    const errorSummary = workspace.querySelector('.validation-summary-errors');
    if (errorSummary) { errorSummary.tabIndex = -1; errorSummary.focus(); }
    workspace.querySelectorAll('.input-validation-error').forEach(input => input.setAttribute('aria-invalid', 'true'));
    workspace.querySelectorAll('input[type=password]').forEach(input => {
        const toggle = document.createElement('button');
        toggle.type = 'button'; toggle.className = 'password-visibility btn btn-outline-secondary';
        toggle.textContent = 'Show password'; toggle.setAttribute('aria-pressed', 'false');
        if (input.id) toggle.setAttribute('aria-controls', input.id);
        toggle.addEventListener('click', () => {
            const visible = input.type === 'password'; input.type = visible ? 'text' : 'password';
            toggle.textContent = visible ? 'Hide password' : 'Show password';
            toggle.setAttribute('aria-pressed', String(visible));
        });
        input.after(toggle);
    });
    workspace.querySelector('[data-print-receipt]')?.addEventListener('click', () => window.print());
    const dialog = document.createElement('dialog');
    dialog.className = 'production-confirmation';
    dialog.setAttribute('aria-labelledby', 'production-confirm-title');
    const heading = document.createElement('h2'); heading.id = 'production-confirm-title'; heading.textContent = 'Review before continuing';
    const explanation = document.createElement('p');
    const actions = document.createElement('div'); actions.className = 'production-form-actions';
    const cancel = document.createElement('button'); cancel.type = 'button'; cancel.className = 'btn btn-outline-primary'; cancel.textContent = 'Go back';
    const confirm = document.createElement('button'); confirm.type = 'button'; confirm.className = 'btn btn-primary'; confirm.textContent = 'Continue';
    actions.append(cancel, confirm); dialog.append(heading, explanation, actions); document.body.append(dialog);
    let nextAction = null;
    cancel.addEventListener('click', () => dialog.close());
    dialog.addEventListener('close', () => { nextAction = null; });
    confirm.addEventListener('click', () => {
        const action = nextAction;
        nextAction = null;
        dialog.close();
        if (!action) return;
        accepted.add(action.form);
        try { action.form.requestSubmit(action.button || undefined); }
        finally { accepted.delete(action.form); }
    });
    workspace.querySelectorAll('textarea[maxlength]').forEach(input => {
        const counter = document.createElement('small'); counter.className = 'form-help character-count';
        const update = () => { counter.textContent = `${input.value.length} / ${input.maxLength} characters`; };
        input.after(counter); input.addEventListener('input', update); update();
    });
    const calculateBill = form => {
        let cents = 0n;
        let valid = true;
        form.querySelectorAll('[data-charge-amount]').forEach(input => {
            const value = input.value;
            if (!value) return;
            if (!/^\d+(?:\.\d{1,2})?$/.test(value)) { valid = false; return; }
            const [whole, fraction = ''] = value.split('.');
            cents += BigInt(whole) * 100n + BigInt(fraction.padEnd(2, '0'));
        });
        const output = form.querySelector('[data-bill-total]');
        output.textContent = valid ? `${(cents / 100n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ',')}.${(cents % 100n).toString().padStart(2, '0')}` : 'Check charge amounts';
    };
    forms.forEach(form => {
        form.querySelectorAll('input,textarea,select').forEach(input => input.addEventListener('input', () => input.setCustomValidity('')));
        const password = form.elements.namedItem('NewPassword') || form.elements.namedItem('Password');
        const repeatPassword = form.elements.namedItem('ConfirmPassword');
        if (password && repeatPassword) {
            const validate = () => repeatPassword.setCustomValidity(repeatPassword.value && repeatPassword.value !== password.value ? 'The passwords do not match.' : '');
            password.addEventListener('input', validate); repeatPassword.addEventListener('input', validate);
        }
        const availability = form.elements.namedItem('Form.Availability');
        const availableFrom = form.elements.namedItem('Form.AvailableFrom');
        if (availability && availableFrom) {
            const update = () => { availableFrom.required = availability.value === 'Available'; };
            availability.addEventListener('change', update); update();
        }
        const audiences = [...form.querySelectorAll('input[name="Form.Audiences"]')];
        const validateAudience = () => {
            if (audiences.length) audiences[0].setCustomValidity(audiences.some(input => input.checked) ? '' : 'Choose at least one intended audience.');
        };
        audiences.forEach(input => input.addEventListener('change', validateAudience));
        validateAudience();
        const imageOrder = [...form.querySelectorAll('select[name="ImageIds"]')];
        const validateOrder = () => {
            imageOrder.forEach(input => input.setCustomValidity(''));
            if (imageOrder.length && new Set(imageOrder.map(input => input.value)).size !== imageOrder.length)
                imageOrder[0].setCustomValidity('Use each image once in the display order.');
        };
        imageOrder.forEach(input => input.addEventListener('change', validateOrder)); validateOrder();
        if (form.matches('[data-bill-form]')) { form.addEventListener('input', () => calculateBill(form)); calculateBill(form); }
        if (form.matches('[data-ledger-form]')) {
            const type = form.elements.namedItem('Type');
            const bill = form.elements.namedItem('BillId');
            const update = () => { if (bill) bill.required = type.value === 'Applied'; };
            type.addEventListener('change', update); update();
        }
        form.addEventListener('submit', event => {
            if (pending.has(form)) { event.preventDefault(); return; }
            const button = event.submitter;
            const firstDay = form.querySelector('[data-first-day]');
            if (firstDay?.value && !firstDay.value.endsWith('-01')) firstDay.setCustomValidity('Choose the first day of the billing month.');
            if (form.matches('[data-payment-review]')) {
                const note = form.elements.namedItem('Note');
                const limit = button?.value === 'false' ? 255 : 500;
                if (!note.value.trim()) note.setCustomValidity('Enter a confirmation note or rejection reason.');
                else if (note.value.length > limit) note.setCustomValidity(`Use at most ${limit} characters for this decision.`);
            }
            if (!form.reportValidity()) { event.preventDefault(); return; }
            const message = button?.dataset.confirm || form.dataset.confirm;
            if (message && !accepted.has(form) && typeof dialog.showModal === 'function') {
                event.preventDefault();
                explanation.textContent = message;
                confirm.textContent = button?.textContent.trim() || 'Continue';
                nextAction = { form, button };
                dialog.showModal(); return;
            }
            if (form.method.toLowerCase() === 'post') {
                submitting = true;
                pending.add(form); form.setAttribute('aria-busy', 'true');
                form.querySelectorAll('button[type=submit],button:not([type])').forEach(item => item.setAttribute('aria-disabled', 'true'));
                const status = document.createElement('p'); status.className = 'submission-status'; status.setAttribute('role', 'status'); status.textContent = 'Submitting… Please wait for the server response.'; form.append(status);
            }
        });
    });
    window.addEventListener('pageshow', () => {
        submitting = false;
        pending = new WeakSet();
        forms.forEach(form => { form.removeAttribute('aria-busy'); form.querySelectorAll('[aria-disabled=true]').forEach(button => button.removeAttribute('aria-disabled')); form.querySelectorAll('.submission-status').forEach(item => item.remove()); });
    });
    workspace.querySelector('[data-return-to-form]')?.addEventListener('click', event => { if (history.length > 1) { event.preventDefault(); history.back(); } });
})();
