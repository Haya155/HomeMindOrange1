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
  function selected() {
    const active = device.selectedOptions[0]?.dataset.warranty === 'active';
    return !!device.value && !!document.querySelector(`input[name="${active ? 'ServiceCenterId' : 'TechnicianId'}"]:checked`);
  }
  function refreshSend() { send.disabled = !selected(); }
  document.getElementById('continueDispatch').addEventListener('click', () => {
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
    const option = device.options[device.selectedIndex];
    const active = option && option.dataset.warranty === 'active';
    if (!device.value || !(active ? document.querySelector('input[name="ServiceCenterId"]:checked') : document.querySelector('input[name="TechnicianId"]:checked'))) {
      e.preventDefault(); alert(active ? 'Choose an authorized center.' : 'Choose an available technician.'); return;
    }
    document.getElementById('sendServiceRequest').disabled = true;
  });
  update();
})();
