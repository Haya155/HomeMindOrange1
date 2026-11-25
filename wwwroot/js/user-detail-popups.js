(function () {
  const dialog = document.createElement('dialog');
  dialog.className = 'hm-user-dialog';
  dialog.setAttribute('aria-labelledby', 'hmUserDialogTitle');
  dialog.innerHTML = `
    <div class="hm-user-dialog__head">
      <div><p class="hm-user-dialog__eyebrow" id="hmUserDialogEyebrow">DETAILS</p><h2 class="hm-user-dialog__title" id="hmUserDialogTitle">Details</h2></div>
      <button type="button" class="hm-user-dialog__close" aria-label="Close">&times;</button>
    </div>
    <div class="hm-user-dialog__body" id="hmUserDialogBody"></div>`;
  document.body.appendChild(dialog);
  const body = dialog.querySelector('#hmUserDialogBody');
  const title = dialog.querySelector('#hmUserDialogTitle');
  const eyebrow = dialog.querySelector('#hmUserDialogEyebrow');

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  }
  function addRows(rows) {
    const list = el('dl', 'hm-user-dialog__rows');
    rows.filter(row => row && row[1]).forEach(([label, value]) => {
      const item = el('div', 'hm-user-dialog__row');
      item.append(el('dt', '', label), el('dd', '', value));
      list.appendChild(item);
    });
    body.appendChild(list);
  }
  function addSummary(icon, heading, subline, badge) {
    const summary = el('div', 'hm-user-dialog__summary');
    const iconBox = el('span', 'hm-user-dialog__icon');
    const i = el('i', 'bi ' + (icon || 'bi-cpu'));
    i.setAttribute('aria-hidden', 'true'); iconBox.appendChild(i);
    const copy = el('div'); copy.append(el('strong', '', heading), el('span', '', subline || ''));
    summary.append(iconBox, copy);
    if (badge) summary.append(el('span', 'hm-user-dialog__badge', badge));
    body.appendChild(summary);
  }
  function addNote(message) { body.appendChild(el('p', 'hm-user-dialog__note', message)); }
  function open(titleText, eyebrowText) {
    title.textContent = titleText || 'Details';
    eyebrow.textContent = eyebrowText || 'DETAILS';
    body.replaceChildren();
    if (typeof dialog.showModal === 'function') dialog.showModal();
    else dialog.setAttribute('open', '');
  }
  function close() { if (typeof dialog.close === 'function') dialog.close(); else dialog.removeAttribute('open'); }
  function addCloseAction(label) {
    const actions = el('div', 'hm-user-dialog__actions');
    const button = el('button', 'hm-user-dialog__button', label || 'Done');
    button.type = 'button'; button.addEventListener('click', close); actions.appendChild(button); body.appendChild(actions);
  }

  dialog.querySelector('.hm-user-dialog__close').addEventListener('click', close);
  dialog.addEventListener('click', event => { if (event.target === dialog) close(); });

  function showDevice(card) {
    const name = card.querySelector('.device-content h3')?.textContent.trim() || 'Device';
    const brand = card.querySelector('.device-brand')?.textContent.trim() || '—';
    const kind = card.querySelector('.device-type')?.textContent.trim() || name;
    const info = Array.from(card.querySelectorAll('.device-info > div')).map(x => x.textContent.replace(/\s+/g, ' ').trim());
    const location = info[0] || card.dataset.room || '—';
    const warranty = info.find(x => /warranty/i.test(x)) || 'Not recorded';
    const status = card.querySelector('.device-status')?.textContent.trim() || 'Registered';
    const icon = card.querySelector('.device-image i')?.className.replace('bi ', '') || 'bi-cpu';
    open(name, 'DEVICE DETAILS');
    addSummary(icon, brand + ' · ' + kind.toLowerCase(), location, status);
    addRows([['Device type', kind], ['Manufacturer', brand], ['Location', location], ['Warranty', warranty]]);
    addNote('This is the information currently saved in your device record.');
    addCloseAction('Close');
  }

  function showWarranty(card) {
    const name = card.querySelector('.device-info h3')?.textContent.trim() || 'Device warranty';
    const subline = card.querySelector('.device-info p')?.textContent.replace(/\s+/g, ' ').trim() || '';
    const status = card.querySelector('.status-badge')?.textContent.trim() || 'Warranty';
    const icon = card.querySelector('.device-icon i')?.className.replace('bi ', '') || 'bi-shield-check';
    const rows = Array.from(card.querySelectorAll('.warranty-details .detail-row')).map(row => [
      row.querySelector('span')?.textContent.trim() || 'Detail',
      row.querySelector('strong')?.textContent.trim() || ''
    ]);
    const remaining = card.querySelector('.progress-label strong')?.textContent.trim();
    rows.push(['Coverage remaining', remaining || (status.includes('Expired') ? 'Expired' : '—')]);
    open(name, 'WARRANTY DETAILS');
    addSummary(icon, subline, 'Warranty record', status);
    addRows(rows);
    addNote('The authorized agent confirms whether a specific fault is covered.');
    addCloseAction('Close');
  }

  function showService(card) {
    const name = card.querySelector('.service-info h3')?.textContent.trim() || 'Service request';
    const status = card.querySelector('.service-info .status')?.textContent.trim() || 'Request received';
    const deviceLine = card.querySelector('.device-name')?.textContent.replace(/\s+/g, ' ').trim() || '';
    const meta = Array.from(card.querySelectorAll('.service-meta > span')).map(x => x.textContent.replace(/\s+/g, ' ').trim()).filter(Boolean);
    const cost = card.querySelector('.price')?.textContent.replace(/\s+/g, ' ').trim() || '';
    const technician = meta[2] || meta.find(x => /person|technician|assigned/i.test(x)) || 'Not assigned yet';
    const serviceType = meta[0] || 'Service';
    const date = meta.find(x => /\b(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\b|\d{4}/i.test(x)) || '';
    const progress = /complete|finished|closed/i.test(status) ? 3 : /progress|working|started/i.test(status) ? 2 : /assigned|accepted|awaiting|selected/i.test(status) ? 1 : 0;
    const steps = ['Request received', 'Provider assigned', 'Work in progress', 'Completed'];
    open(name, 'SERVICE TRACKING');
    addSummary('bi-tools', deviceLine || name, serviceType, status);
    const timeline = el('div', 'hm-user-dialog__timeline');
    steps.forEach((step, index) => {
      const node = el('div', 'hm-user-dialog__step' + (index <= progress ? ' is-done' : '') + (index === progress ? ' is-current' : ''), step);
      timeline.appendChild(node);
    });
    body.appendChild(timeline);
    addRows([['Service type', serviceType], ['Technician', technician.replace(/^.*?person\s*/i, '')], ['Date', date], ['Estimated / final cost', cost]]);
    if (/finding|pending|received/i.test(status)) addNote('Your request is registered. The service provider has not assigned a technician yet.');
    else if (/progress/i.test(status)) addNote('The technician is working on the service. The status will change when the work is completed.');
    else if (/complete|finished/i.test(status)) addNote('The service is complete. Review the final service result in your history.');
    else addNote('Follow the status here. Updates appear as the provider reviews and completes the request.');
    addCloseAction('Close');
  }

  document.addEventListener('click', event => {
    const deviceButton = event.target.closest('.device-preview-button');
    if (deviceButton) { event.preventDefault(); const card = deviceButton.closest('.device-card'); if (card) showDevice(card); return; }
    const warrantyButton = event.target.closest('.warranty-preview-button');
    if (warrantyButton) { event.preventDefault(); const card = warrantyButton.closest('.warranty-card'); if (card) showWarranty(card); return; }
  });
})();
