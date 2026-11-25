(function(){
  const STORAGE_KEY = 'homemindServiceRequests';
  const readRequests = () => {
    try {
      const value = JSON.parse(localStorage.getItem(STORAGE_KEY) || '[]');
      return Array.isArray(value) ? value : [];
    } catch (_) { return []; }
  };
  const writeRequests = items => localStorage.setItem(STORAGE_KEY, JSON.stringify(items));
  const newId = () => 'HM-' + Date.now().toString().slice(-8);

  function context(panel){
    const heading = panel.querySelector('.panel-header h2')?.textContent.trim() || '';
    const meta = Array.from(panel.querySelectorAll('.assign-meta span')).map(x => x.textContent.trim());
    const site = (meta.find(x => x.startsWith('Site:')) || 'Site: Amman').replace(/^Site:\s*/, '');
    const issue = (meta.find(x => x.startsWith('Issue:')) || 'Issue: Maintenance request').replace(/^Issue:\s*/, '');
    const request = panel.id === 'assign-generator' ? 'HM-310' : panel.id === 'assign-elevator' ? 'HM-311' : 'HM-318';
    return { device: heading.split('—')[0].trim(), brand: (heading.split('—')[1] || '').trim(), issue, location: site, request };
  }

  function saveRequest(data, routeType, provider, status){
    const items = readRequests();
    const record = {
      id: data.request,
      customerType: 'company',
      device: data.device,
      brand: data.brand,
      issue: data.issue,
      location: data.location,
      serviceType: 'Maintenance',
      warrantyStatus: routeType === 'authorized-center' ? 'Active' : 'Expired',
      routeType,
      provider,
      assignedTechnician: routeType === 'company-internal' ? provider : '',
      status,
      statusCode: window.HM_STATUS ? window.HM_STATUS.toCode(status) : '',
      route: routeType === 'authorized-center' ? 'center' : (routeType === 'company-internal' ? 'internal' : 'independent'),
      createdAt: new Date().toISOString()
    };
    const index = items.findIndex(x => x.id === record.id);
    if (index >= 0) items[index] = { ...items[index], ...record };
    else items.unshift(record);
    writeRequests(items);
  }

  function renderCompanyRequests(){
    const tableBody = document.querySelector('.data-table tbody');
    if (!tableBody) return;
    const params = new URLSearchParams(location.search);
    const requests = readRequests();
    requests.filter(item => item.customerType === 'company').forEach(item => {
      let row = tableBody.querySelector('tr[data-request-id="' + CSS.escape(item.id) + '"]');
      if (!row) {
        row = document.createElement('tr');
        row.dataset.requestId = item.id;
        tableBody.prepend(row);
      }
      const assigned = item.assignedTechnician || item.provider || (item.routeType === 'authorized-center' ? 'Authorized agent' : 'HOMEmind service network');
      const status = item.status || 'Request sent';
      const opened = item.createdAt ? new Date(item.createdAt).toLocaleDateString() : 'Today';
      const values = [item.device || 'Equipment', item.brand || '—', item.warrantyStatus === 'Active' || item.warrantyStatus === 'active' ? 'Warranty Active' : 'Warranty Expired', item.issue || 'Inspection requested', item.location || '—', assigned, status, opened];
      row.replaceChildren();
      values.forEach((value, index) => {
        const cell = document.createElement('td');
        if (index === 0) { const strong = document.createElement('strong'); strong.textContent = value; cell.appendChild(strong); }
        else if (index === 2) { const badge = document.createElement('span'); badge.className = 'badge ' + (value === 'Warranty Active' ? 'badge-paid' : 'badge-urgent'); badge.textContent = value; cell.appendChild(badge); }
        else if (index === 5) { cell.textContent = value; const tag = document.createElement('span'); tag.className = 'route-tag'; tag.textContent = item.routeType === 'authorized-center' ? 'Authorized agent' : item.routeType === 'company-internal' ? 'Company technician' : 'Independent network'; cell.appendChild(tag); }
        else if (index === 6) { const badge = document.createElement('span'); badge.className = 'badge ' + (/progress|assigned/i.test(value) ? 'badge-progress' : 'badge-new'); badge.textContent = value; cell.appendChild(badge); }
        else cell.textContent = value;
        row.appendChild(cell);
      });
    });

    const submittedId = params.get('submitted');
    if (submittedId) {
      const request = requests.find(item => item.id === submittedId);
      if (request && !document.querySelector('.hm-request-confirmation')) {
        const notice = document.createElement('div');
        notice.className = 'hm-request-confirmation';
        const text = request.routeType === 'authorized-center'
          ? 'The request was sent to the authorized brand agent. The center will verify coverage and assign its own technician.'
          : request.routeType === 'company-internal'
            ? 'The request has been assigned to ' + (request.assignedTechnician || request.provider || 'your company technician') + '.'
            : 'The request was sent to HOMEmind’s independent service network.';
        notice.innerHTML = '<i class="bi bi-check-circle-fill" aria-hidden="true"></i><div><strong>Request submitted</strong><p></p></div>';
        notice.querySelector('p').textContent = text;
        document.querySelector('.topbar')?.insertAdjacentElement('afterend', notice);
        window.history.replaceState({}, '', location.pathname);
      }
    }
  }

  function setupNewRequestForm(){
    const params = new URLSearchParams(location.search);
    const panel = document.getElementById('create-company-request');
    const form = document.getElementById('company-service-request-form');
    if (!panel || !form) return;

    const technicianInput = document.getElementById('company-selected-technician');
    const specialtyLabel = document.getElementById('company-technician-specialty');
    const deviceSelect = document.getElementById('company-request-device');
    const routingNote = document.getElementById('company-warranty-routing-note');
    const selectedTechnician = params.get('technician') || '';
    const specialty = params.get('specialty') || '';

    if (params.get('newRequest') === '1') {
      panel.hidden = false;
      technicianInput.value = selectedTechnician;
      specialtyLabel.textContent = specialty ? 'Specialty: ' + specialty : '';
      requestAnimationFrame(() => panel.scrollIntoView({ behavior: 'smooth', block: 'start' }));
    }

    function updateRoutingNote(){
      const option = deviceSelect.options[deviceSelect.selectedIndex];
      if (!option || !option.dataset.warranty) {
        routingNote.textContent = 'Choose equipment to see how the request will be routed.';
        routingNote.classList.remove('is-active-warranty');
        return;
      }
      if (option.dataset.warranty === 'Active') {
        routingNote.textContent = 'This device is under warranty. HOMEmind will send the request to its authorized agent, which assigns its own technician.';
        routingNote.classList.add('is-active-warranty');
      } else {
        routingNote.textContent = selectedTechnician
          ? 'This device is outside warranty. The request will be assigned to ' + selectedTechnician + '.'
          : 'This device is outside warranty. Select a company technician before submitting.';
        routingNote.classList.remove('is-active-warranty');
      }
    }
    deviceSelect?.addEventListener('change', updateRoutingNote);

    form.addEventListener('submit', function(event){
      event.preventDefault();
      if (!form.reportValidity()) return;
      const option = deviceSelect.options[deviceSelect.selectedIndex];
      const warrantyStatus = option.dataset.warranty;
      const routeType = warrantyStatus === 'Active' ? 'authorized-center' : 'company-internal';
      if (routeType === 'company-internal' && !selectedTechnician) {
        alert('Choose an available company technician first.');
        return;
      }
      const device = option.value;
      const brand = option.dataset.brand || '';
      const provider = routeType === 'authorized-center' ? 'Authorized ' + brand + ' Agent' : selectedTechnician;
      const requestId = newId();
      const record = {
        id: requestId,
        customerType: 'company',
        device,
        brand,
        issue: document.getElementById('company-request-issue').value.trim(),
        location: document.getElementById('company-request-location').value,
        priority: document.getElementById('company-request-priority').value,
        serviceType: 'Maintenance',
        warrantyStatus,
        routeType,
        provider,
        assignedTechnician: routeType === 'company-internal' ? selectedTechnician : '',
        status: routeType === 'authorized-center' ? 'Sent to authorized agent' : 'Assigned to ' + selectedTechnician,
        createdAt: new Date().toISOString()
      };
      const items = readRequests();
      items.unshift(record);
      writeRequests(items);
      window.location.href = '/company-requests?submitted=' + encodeURIComponent(requestId);
    });
    updateRoutingNote();
  }

  renderCompanyRequests();
  setupNewRequestForm();

  document.querySelectorAll('.assign-panel').forEach(panel => {
    const confirm = panel.querySelector('.provider-confirm');
    if (!confirm) return;
    const data = context(panel);
    if (panel.id === 'assign-generator' || panel.id === 'assign-elevator') {
      const link = confirm.querySelector('a.btn-primary-custom');
      if (!link) return;
      link.addEventListener('click', function(event){
        event.preventDefault();
        const center = 'Authorized ' + data.brand + ' Agent';
        saveRequest(data, 'authorized-center', center, 'Sent to authorized agent');
        window.location.href = '/company-requests?submitted=' + encodeURIComponent(data.request);
      });
    }
    if (panel.id === 'assign-pump') {
      const links = confirm.querySelectorAll('.company-route-actions a');
      const inHouseLink = links[0], independentLink = links[1];
      if (inHouseLink) inHouseLink.addEventListener('click', function(event){
        const selected = panel.querySelector('input[name="assign-pump"]:checked');
        const card = selected && selected.closest('.provider-card');
        const tag = card && card.querySelector('.provider-tag');
        if (!selected || !tag || !tag.classList.contains('inhouse')) {
          event.preventDefault();
          alert('Select a technician from your company team.');
          return;
        }
        const name = card.querySelector('h4')?.textContent.trim() || 'Company technician';
        event.preventDefault();
        saveRequest(data, 'company-internal', name, 'Assigned to ' + name);
        window.location.href = '/company-requests?submitted=' + encodeURIComponent(data.request);
      });
      if (independentLink) independentLink.addEventListener('click', function(event){
        event.preventDefault();
        saveRequest(data, 'independent', 'HOMEmind independent technician network', 'Finding an available technician');
        window.location.href = '/company-requests?submitted=' + encodeURIComponent(data.request);
      });
    }
  });
})();
