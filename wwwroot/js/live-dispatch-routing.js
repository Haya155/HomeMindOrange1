(function () {
  const device = document.getElementById('device');
  const form = document.getElementById('serviceRequestForm');
  if (!device || !form) return;
  const params = new URLSearchParams(window.location.search);
  const requestedId = params.get('deviceId');
  if (requestedId && Array.from(device.options).some(o => o.value === requestedId)) device.value = requestedId;
  if (params.get('issue')) document.getElementById('problem').value = params.get('issue');
  if (params.get('location')) document.getElementById('location').value = params.get('location');
  const first = document.getElementById('dispatchStepOne');
  const second = document.getElementById('providers');
  const send = document.getElementById('sendServiceRequest');
  // Validate the selected appointment in Jordan time, including on final submit.
  const date = form.querySelector('[name="PreferredDate"]');
  const time = form.querySelector('[name="PreferredTime"]');
  function validateAppointment() {
    if (!date || !time) return true;
    const ar = document.documentElement.lang.toLowerCase().startsWith('ar');
    const parts = Object.fromEntries(new Intl.DateTimeFormat('en-GB', {
      timeZone: 'Asia/Amman', year: 'numeric', month: '2-digit', day: '2-digit',
      hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
    }).formatToParts(new Date()).map(p => [p.type, p.value]));
    const today = `${parts.year}-${parts.month}-${parts.day}`;
    const minutes = Number(parts.hour) * 60 + Number(parts.minute);
    date.min = today;
    date.setCustomValidity(date.value && date.value < today ? (ar ? 'اختاري تاريخ اليوم أو تاريخاً مستقبلياً.' : 'Choose today or a future date.') : '');
    Array.from(time.options).forEach((option, index) => {
      option.disabled = date.value === today && minutes >= (10 + index * 2) * 60;
    });
    const invalid = time.selectedOptions[0]?.disabled;
    time.setCustomValidity(invalid ? (ar ? 'هذا الموعد بدأ بالفعل. اختاري موعداً مستقبلياً.' : 'This time slot has already started. Choose a future slot.') : '');
    return date.checkValidity() && time.checkValidity();
  }
  if (date && time) {
    date.addEventListener('change', validateAppointment);
    time.addEventListener('change', validateAppointment);
    validateAppointment();
  }
  function selected() {
    const active = device.selectedOptions[0]?.dataset.warranty === 'active';
    return !!device.value && !!document.querySelector(`input[name="${active ? 'ServiceCenterId' : 'TechnicianId'}"]:checked`);
  }
  function refreshSend() { send.disabled = !selected(); }
  document.getElementById('continueDispatch').addEventListener('click', () => {
    validateAppointment();
    if (!form.reportValidity()) return;
    first.hidden = true; second.hidden = false; refreshSend(); second.scrollIntoView({block:'start'});
  });
  document.getElementById('backDispatch').addEventListener('click', () => {
    second.hidden = true; first.hidden = false; first.scrollIntoView({block:'start'});
  });
  function update() {
    const option = device.options[device.selectedIndex];
    const active = option && option.dataset.warranty === 'active';
    const category = option ? option.dataset.category : '';
    const manufacturer = option ? option.dataset.manufacturer : '';
    const picker = document.getElementById('technicianPicker');
    const centers = document.getElementById('authorizedCenterPicker');
    picker.hidden = !option || !option.value || active;
    centers.hidden = !option || !option.value || !active;
    document.getElementById('activeWarrantyMessage').hidden = !active;
    document.getElementById('expiredWarrantyMessage').hidden = !option || !option.value || active;
    document.querySelector('.auto-route-card').hidden = !active;
    document.getElementById('providerSectionTitle').textContent = active ? 'Authorized service center' : 'Independent technician';
    document.getElementById('summaryRoutingTitle').textContent = active ? 'Authorized service center' : 'Choose your technician';
    document.getElementById('summaryRoutingDescription').textContent = active ? 'Choose a subscribed center for your device brand.' : 'Choose a subscribed technician for your device category.';
    const title = document.getElementById('routeTitle');
    if (title) title.textContent = (option?.dataset.brand || '') + ' authorized service center';
    let techCount = 0;
    document.querySelectorAll('#technicianPicker .provider-card').forEach(card => {
      const match = card.dataset.categoryIds.split(',').includes(category);
      card.hidden = !match;
      if (!match) card.querySelector('input').checked = false;
      else techCount++;
    });
    let centerCount = 0;
    document.querySelectorAll('#authorizedCenterPicker .provider-card').forEach(card => {
      const match = card.dataset.brandIds.split(',').includes(manufacturer);
      card.hidden = !match;
      if (!match) card.querySelector('input').checked = false;
      else centerCount++;
    });
    document.getElementById('noMatchingTechnicians').hidden = techCount !== 0;
    document.getElementById('noMatchingCenters').hidden = centerCount !== 0;
    refreshSend();
  }
  device.addEventListener('change', update);
  document.querySelectorAll('.provider-radio').forEach(input => input.addEventListener('change', () => {
    document.querySelectorAll('.provider-card').forEach(card => card.classList.toggle('is-selected', !!card.querySelector('input:checked')));
    refreshSend();
  }));
  form.addEventListener('submit', e => {
    if (!validateAppointment()) {
      e.preventDefault(); second.hidden = true; first.hidden = false; form.reportValidity(); return;
    }
    const option = device.options[device.selectedIndex];
    const active = option && option.dataset.warranty === 'active';
    if (!device.value || !(active ? document.querySelector('input[name="ServiceCenterId"]:checked') : document.querySelector('input[name="TechnicianId"]:checked'))) {
      e.preventDefault(); alert(active ? 'Choose an authorized center.' : 'Choose an available technician.'); return;
    }
    document.getElementById('sendServiceRequest').disabled = true;
  });
  update();
  const active = device.selectedOptions[0]?.dataset.warranty === 'active';
  const preferred = params.get(active ? 'preferredCenterId' : 'preferredTechnicianId');
  if (preferred && device.value) {
    const name = active ? 'ServiceCenterId' : 'TechnicianId';
    const candidate = [...document.querySelectorAll('input[name="' + name + '"]')].find(input => input.value === preferred && !input.closest('.provider-card')?.hidden);
    if (candidate) { candidate.checked = true; candidate.dispatchEvent(new Event('change')); }
  }
})();
