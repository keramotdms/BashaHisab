(() => {
  'use strict';
  const dialog = document.querySelector('#preview-dialog');
  const show = (title, message) => {
    document.querySelector('#dialog-title').textContent = title;
    document.querySelector('#dialog-message').textContent = message;
    dialog.showModal();
  };
  document.querySelectorAll('[data-preview]').forEach(button => button.addEventListener('click', () => show(button.dataset.preview, button.dataset.message)));
  document.querySelectorAll('[data-close]').forEach(button => button.addEventListener('click', () => dialog.close()));
  let toastTimer;
  const toast = message => {
    const box = document.querySelector('.toast');
    box.textContent = message;
    box.hidden = false;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => { box.hidden = true; }, 4000);
  };
  document.querySelectorAll('.save-home').forEach(button => button.addEventListener('click', () => {
    const saved = button.getAttribute('aria-pressed') !== 'true';
    button.setAttribute('aria-pressed', String(saved));
    button.textContent = button.closest('.home-art') ? (saved ? '♥' : '♡') : (saved ? '♥ Saved in preview' : '♡ Save this home');
    toast(saved ? 'Saved appearance preview. Resets on reload; no account data saved.' : 'Removed from the preview selection.');
  }));
  const filter = document.querySelector('[data-filter-form]');
  if (filter) {
    const apply = () => {
      const data = Object.fromEntries(new FormData(filter));
      const number = name => Number(data[name] || 0);
      const max = filter.elements.namedItem('maxRent');
      max.setCustomValidity(data.maxRent && number('maxRent') < number('minRent') ? 'Maximum rent must be at least the minimum rent.' : '');
      const maxSize = filter.elements.namedItem('maxSize');
      maxSize.setCustomValidity(data.maxSize && number('maxSize') < number('minSize') ? 'Maximum size must be at least the minimum size.' : '');
      if (!filter.reportValidity()) return;
      let count = 0;
      document.querySelectorAll('[data-home]').forEach(card => {
        const h = card.dataset;
        const visible = h.area.includes(data.location.trim().toLowerCase()) && +h.rent >= number('minRent') && (!data.maxRent || +h.rent <= number('maxRent')) && +h.beds >= number('beds') && +h.baths >= number('baths') && (!data.date || h.date <= data.date) && (!data.type || h.type === data.type) && (!data.propertyType || h.propertyType === data.propertyType) && (!data.furnishing || h.furnishing === data.furnishing) && (!data.parking || h.parking === data.parking) && (!data.floor || +h.floor === number('floor')) && +h.size >= number('minSize') && (!data.maxSize || +h.size <= number('maxSize')) && (!data.amenity || h.amenities.split(',').includes(data.amenity));
        card.hidden = !visible;
        if (visible) count++;
      });
      document.querySelector('[data-result-count]').textContent = count;
      document.querySelector('[data-no-homes]').hidden = count > 0;
    };
    filter.addEventListener('submit', event => { event.preventDefault(); apply(); });
    filter.addEventListener('input', () => { filter.elements.namedItem('maxRent').setCustomValidity(''); filter.elements.namedItem('maxSize').setCustomValidity(''); });
    filter.addEventListener('reset', () => setTimeout(apply, 0));
  }
  document.querySelector('[data-record-search]')?.addEventListener('input', event => {
    let count = 0;
    document.querySelectorAll('[data-record-row]').forEach(row => { row.hidden = !row.textContent.toLowerCase().includes(event.target.value.trim().toLowerCase()); if (!row.hidden) count++; });
    document.querySelector('[data-no-records]').hidden = count > 0;
  });
  document.querySelector('[data-mark-read]')?.addEventListener('click', () => {
    document.querySelectorAll('.notification-item').forEach(item => item.classList.remove('unread'));
    toast('Sample items marked read in this page only.');
  });
  document.querySelector('[data-print]')?.addEventListener('click', () => window.print());
  const wizard = document.querySelector('[data-wizard]');
  if (wizard) {
    const steps = [...wizard.querySelectorAll('[data-step]')];
    const labels = [...wizard.querySelectorAll('[data-step-label]')];
    let current = 0;
    wizard.noValidate = true;
    const update = () => {
      steps.forEach((step, i) => { step.hidden = i !== current; });
      labels.forEach((label, i) => { if (i === current) label.setAttribute('aria-current', 'step'); else label.removeAttribute('aria-current'); });
      wizard.querySelector('[data-wizard-back]').hidden = current === 0;
      wizard.querySelector('[data-wizard-next]').textContent = current === steps.length - 1 ? 'Preview review submission →' : 'Continue →';
      const data = new FormData(wizard);
      wizard.querySelectorAll('[data-summary]').forEach(item => { item.textContent = data.get(item.dataset.summary) || 'Not supplied'; });
      const heading = steps[current].querySelector('h2');
      heading.tabIndex = -1;
      heading.focus({ preventScroll: true });
    };
    wizard.addEventListener('submit', event => {
      event.preventDefault();
      const invalid = [...steps[current].querySelectorAll('input,select,textarea')].find(input => !input.checkValidity());
      if (invalid) { invalid.reportValidity(); return; }
      if (current < steps.length - 1) { current++; update(); }
      else show('Listing review preview', 'No property, unit or listing was created. This demonstrates the review step before authorized publication checks.');
    });
    wizard.querySelector('[data-wizard-back]').addEventListener('click', () => { current = Math.max(0, current - 1); update(); });
  }
})();

// Interactive product walkthrough. Session-only demo state; never calls application APIs.
(() => {
  'use strict';
  const main = document.querySelector('[data-screen]');
  if (!main) return;
  const key = 'bashahishab-design-v2';
  let state;
  try { state = JSON.parse(sessionStorage.getItem(key) || '{}'); } catch { state = {}; }
  if (!state || typeof state !== 'object' || Array.isArray(state)) state = {};
  const persist = () => { try { sessionStorage.setItem(key, JSON.stringify(state)); } catch { /* File previews may prohibit storage. Current page still works. */ } };
  const element = (tag, text, cls) => { const node = document.createElement(tag); if (text) node.textContent = text; if (cls) node.className = cls; return node; };
  const notify = message => { const box = document.querySelector('.toast'); box.textContent = message; box.hidden = false; setTimeout(() => { box.hidden = true; }, 4500); };
  const controls = element('div', null, 'demo-controls');
  controls.append(element('span', 'Interactive demo · changes stay in this tab only'));
  const reset = element('button', 'Reset demo', 'text-button'); reset.type = 'button';
  reset.addEventListener('click', () => { state = {}; persist(); location.reload(); });
  controls.append(reset); main.prepend(controls);
  const ribbon = document.querySelector('.preview-ribbon>span');
  ribbon.textContent = 'INTERACTIVE DEMO · FICTIONAL DATA · NO LIVE TRANSACTIONS';

  const dialog = document.querySelector('#preview-dialog');
  const body = element('div', null, 'interactive-dialog-body');
  document.querySelector('#dialog-message').after(body);
  const originalClose = dialog.querySelector('.button[data-close]');
  dialog.addEventListener('close', () => { body.replaceChildren(); originalClose.hidden = false; });
  const openForm = (title, fields, action, done) => {
    if (dialog.open) dialog.close();
    body.replaceChildren(); originalClose.hidden = true;
    document.querySelector('#dialog-title').textContent = title;
    document.querySelector('#dialog-message').textContent = 'Simulation only. Use fictional information. Nothing is submitted to the platform.';
    const form = element('form', null, 'demo-form');
    fields.forEach(field => {
      const label = element('label', field.label);
      const input = element(field.options ? 'select' : field.type === 'textarea' ? 'textarea' : 'input');
      input.name = field.name; input.required = field.required !== false;
      if (field.options) field.options.forEach(value => { const option = element('option', value); option.value = value; input.append(option); });
      else if (field.type !== 'textarea') input.type = field.type || 'text';
      if (field.value !== undefined) input.value = field.value;
      if (field.min !== undefined) input.min = field.min;
      if (field.max !== undefined) input.max = field.max;
      input.maxLength = 500;
      label.append(input); form.append(label);
    });
    const actions = element('div', null, 'button-row');
    const cancel = element('button', 'Cancel', 'button quiet'); cancel.type = 'button'; cancel.addEventListener('click', () => dialog.close());
    const submit = element('button', action, 'button primary'); submit.type = 'submit'; actions.append(cancel, submit); form.append(actions);
    form.addEventListener('submit', event => { event.preventDefault(); const values = Object.fromEntries(new FormData(form)); done(values); persist(); dialog.close(); });
    body.append(form); dialog.showModal();
  };
  const result = (target, text) => {
    let panel = target.querySelector('.demo-result');
    if (!panel) { panel = element('div', null, 'inline-note demo-result'); panel.setAttribute('role', 'status'); target.append(panel); }
    panel.textContent = text;
  };

  // Saved selections persist between sample catalogue and saved-home screens in this tab.
  document.querySelectorAll('.save-home').forEach((button, index) => {
    const card = button.closest('[data-home]');
    const detailNames = { 'listing': 'Rahman Villa', 'listing-courtyard': 'The Courtyard', 'listing-green': 'Green Corner', 'listing-studio': 'A quiet little studio' };
    const slug = location.pathname.split('/').at(-1).replace(/^public-/, '').replace(/\.html$/, '');
    const id = card ? card.querySelector('h2').textContent.trim() : (detailNames[slug] || document.querySelector('h1').textContent.trim());
    const paint = () => { const saved = !!state.saved?.[id]; button.setAttribute('aria-pressed', String(saved)); button.textContent = card ? (saved ? '♥' : '♡') : (saved ? '♥ Saved in demo' : '♡ Save this home'); };
    paint();
    button.addEventListener('click', event => { event.stopImmediatePropagation(); state.saved ||= {}; state.saved[id] = !state.saved[id]; persist(); paint(); notify(state.saved[id] ? 'Home saved in this demo tab.' : 'Home removed from your demo saves.'); if (main.dataset.screen === 'saved' && card) card.hidden = !state.saved[id]; }, true);
    if (main.dataset.screen === 'saved' && card) card.hidden = !state.saved?.[id];
  });
  if (main.dataset.screen === 'saved') {
    const note = element('p', 'Save homes in the marketplace to build your demo shortlist.', 'inline-note'); main.querySelector('[data-home-grid]').before(note);
  }
  const grid = document.querySelector('[data-home-grid]');
  if (grid && main.dataset.screen === 'marketplace') {
    const toolbar = element('div', null, 'toolbar');
    const label = element('label', 'Sort homes'); const select = element('select');
    [['default', 'Featured'], ['asc', 'Rent: low to high'], ['desc', 'Rent: high to low']].forEach(([value, text]) => { const option = element('option', text); option.value = value; select.append(option); });
    const cards = [...grid.children];
    select.addEventListener('change', () => { const sorted = [...cards]; if (select.value !== 'default') sorted.sort((a, b) => select.value === 'asc' ? +a.dataset.rent - +b.dataset.rent : +b.dataset.rent - +a.dataset.rent); sorted.forEach(card => grid.append(card)); });
    label.append(select); toolbar.append(label); grid.before(toolbar);
  }

  const compose = document.querySelector('.message-compose textarea');
  if (compose) {
    const thread = compose.closest('section');
    const addMessage = text => { const message = element('div', null, 'message reply'); message.append(element('strong', 'You · demo'), element('p', text), element('small', 'Just now · not sent')); thread.insertBefore(message, compose.closest('label')); };
    (state.messages || []).forEach(addMessage);
    const send = thread.querySelector('[data-preview]'); send.textContent = 'Send demo reply ↗';
    send.addEventListener('click', event => { event.stopImmediatePropagation(); const text = compose.value.trim(); if (!text) { compose.setCustomValidity('Write a sample reply first.'); compose.reportValidity(); return; } state.messages ||= []; state.messages.push(text.slice(0, 2000)); persist(); addMessage(text.slice(0, 2000)); compose.value = ''; notify('Reply added to the demo conversation. No message was sent.'); }, true);
    compose.maxLength = 2000; compose.addEventListener('input', () => compose.setCustomValidity(''));
  }

  // Turn selected explanatory controls into reviewable, validated interaction flows.
  document.querySelectorAll('[data-preview]').forEach(button => {
    const title = button.dataset.preview;
    if (title === 'Reply preview') return;
    const supported = ['New maintenance request', 'Maintenance update', 'Submit payment', 'Review payment', 'Record refund', 'Review capability', 'Review account', 'Review metadata', 'Review restore', 'Approve review', 'Request a correction', 'Report listing', 'Draft preview', 'Save search preferences'];
    if (!supported.includes(title)) return;
    button.addEventListener('click', event => {
      event.stopImmediatePropagation();
      const target = button.closest('.panel') || main;
      if (title === 'New maintenance request') {
        openForm('New repair request', [{ name:'issue', label:'Issue title', value:'Kitchen tap leaking' }, { name:'description', label:'Describe the issue', type:'textarea' }], 'Add demo request', values => { state.repair = values.issue; result(target, `Demo request opened: ${values.issue}. No repair request was submitted.`); notify('Demo repair request added.'); });
      } else if (title === 'Submit payment' || title === 'Record refund') {
        openForm(title, [{ name:'amount', label:'Amount (BDT)', type:'number', min:1, max:title === 'Submit payment' ? 26000 : 52000, value:title === 'Submit payment' ? 26000 : 52000 }, { name:'note', label:'Reference / note', type:'textarea' }], 'Confirm demo entry', values => { result(target, `Demo ${title === 'Submit payment' ? 'payment submission awaiting review' : 'refund entry'}: BDT ${values.amount}. Real balances and receipts are unchanged.`); notify('Demo entry recorded on this page.'); });
      } else if (title === 'Draft preview') {
        const wizard = document.querySelector('[data-wizard]');
        if (wizard) { state.draft = Object.fromEntries(new FormData(wizard)); persist(); notify('Demo draft saved in this tab. Return to this form to continue.'); }
      } else {
        const choices = title === 'Review payment' ? ['Confirm', 'Reject'] : title === 'Review account' ? ['Enable', 'Disable'] : title === 'Review capability' ? ['Approve', 'Reject'] : title === 'Review metadata' ? ['Hide', 'Leave unchanged'] : title === 'Review restore' ? ['Restore to Paused', 'Leave hidden'] : title === 'Maintenance update' ? ['In progress', 'Resolved'] : ['Continue review'];
        openForm(title, [{ name:'decision', label:'Demo decision', options:choices }, { name:'reason', label:'Reason / note', type:'textarea' }], 'Apply demo decision', values => { const row = button.closest('tr'); if (row) row.querySelector('.pill').textContent = `${values.decision} · demo`; result(target, `${values.decision}: ${values.reason}. Simulation only; no live record changed.`); notify('Demo review updated.'); });
      }
    }, true);
  });
  const wizard = document.querySelector('[data-wizard]');
  if (wizard && state.draft) Object.entries(state.draft).forEach(([name, value]) => { const input = wizard.elements.namedItem(name); if (input && input.type !== 'checkbox') input.value = value; });
  const menu = document.querySelector('.mobile-navigation');
  document.querySelectorAll('.nav-content a').forEach(link => link.addEventListener('click', () => { if (menu) menu.open = false; }));
  if (main.dataset.space !== 'public') {
    const bottom = element('nav', null, 'mobile-shortcuts'); bottom.setAttribute('aria-label', 'Quick navigation');
    const links = [...document.querySelectorAll('.nav-content a')];
    [links[0], links.find(link => /inquiries/.test(link.href)), links.find(link => /account$|account\.html$/.test(link.href))].filter(Boolean).forEach(link => { const copy = link.cloneNode(true); bottom.append(copy); });
    document.body.append(bottom);
  }
})();

(() => {
  'use strict';
  const wizard = document.querySelector('[data-wizard]');
  if (!wizard) return;
  const photos = wizard.querySelector('.photo-placeholders');
  const upload = wizard.querySelector('button[disabled]');
  if (photos && upload) {
    upload.disabled = false; upload.textContent = 'Add an illustrative photo';
    const update = () => { const full = [...photos.children].every(slot => slot.classList.contains('sample-photo')); upload.disabled = full; upload.textContent = full ? 'Four sample photos added' : 'Add an illustrative photo'; };
    upload.addEventListener('click', () => {
      const slot = [...photos.children].find(item => !item.classList.contains('sample-photo'));
      if (!slot) return;
      const index = [...photos.children].indexOf(slot) + 1;
      slot.textContent = `Sample photo ${index} · remove`; slot.classList.add('sample-photo');
      slot.tabIndex = 0; slot.setAttribute('role', 'button'); slot.setAttribute('aria-label', `Remove sample photo ${index}`);
      const remove = () => { slot.textContent = `0${index} / Photo slot`; slot.classList.remove('sample-photo'); slot.removeAttribute('role'); slot.removeAttribute('tabindex'); slot.onclick = null; slot.onkeydown = null; update(); };
      slot.onclick = remove; slot.onkeydown = event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); remove(); } }; update();
    });
  }
  wizard.addEventListener('submit', event => {
    const steps = [...wizard.querySelectorAll('[data-step]')];
    if (steps.at(-1).hidden) return;
    event.preventDefault(); event.stopImmediatePropagation();
    const summary = document.createElement('div'); summary.className = 'inline-note demo-result'; summary.setAttribute('role', 'status');
    summary.textContent = 'Demo offer prepared for review. No property was created or published. You can go back to edit the sample details or reset the demo.';
    wizard.querySelector('.demo-result')?.remove(); wizard.querySelector('.wizard-controls').before(summary);
    summary.tabIndex = -1; summary.focus();
  }, true);
})();

