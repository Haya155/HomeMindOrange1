(function () {
  const params = new URLSearchParams(location.search);
  let requests = [];
  try { requests = JSON.parse(localStorage.getItem('homemindServiceRequests') || '[]'); } catch (_) { requests = []; }
  if (!Array.isArray(requests)) requests = [];
  const list = document.querySelector('.service-list');
  if (!list) return;

  function statusLabel(request) {
    if (request.status === 'Assigned to center technician' && request.assignedTechnician) return 'Assigned: ' + request.assignedTechnician;
    if (request.status === 'Accepted by technician' && request.assignedTechnician) return 'Assigned: ' + request.assignedTechnician;
    return request.status || (request.routeType === 'authorized-center' ? 'Sent to agent' : 'Awaiting technician confirmation');
  }
  function addRequestCard(request, isNew) {
    const article = document.createElement('article');
    article.className = 'service-card hm-live-request';
    article.dataset.requestId = request.id;
    const isCenter = request.routeType === 'authorized-center';
    const providerText = isCenter ? 'Authorized agent' : (request.provider || 'Independent technician');
    article.innerHTML = `
      <div class="service-main">
        <div class="device-icon pending-device"><i class="bi ${isCenter ? 'bi-patch-check' : 'bi-person-gear'}" aria-hidden="true"></i></div>
        <div class="service-info">
          <div class="service-title-row"><h3></h3><span class="status pending"></span></div>
          <p class="device-name"></p>
          <div class="service-meta"><span><i class="bi bi-tools" aria-hidden="true"></i> <span class="hm-service-type"></span></span><span><i class="bi bi-diagram-3" aria-hidden="true"></i> <span class="hm-provider"></span></span></div>
        </div>
      </div>
      <div class="service-side"><div class="price">—</div><a class="details-link" href="/services-history?serviceId=${encodeURIComponent(request.id)}">Track Service <i class="bi bi-arrow-right" aria-hidden="true"></i></a></div>`;
    article.querySelector('h3').textContent = request.device || 'Equipment';
    article.querySelector('.status').textContent = statusLabel(request);
    article.querySelector('.device-name').textContent = [request.brand, request.location, 'Request ' + request.id].filter(Boolean).join(' · ');
    article.querySelector('.hm-service-type').textContent = request.serviceType || 'Repair';
    article.querySelector('.hm-provider').textContent = providerText;
    if (request.assignedTechnician) {
      const technician = document.createElement('span');
      technician.innerHTML = '<i class="bi bi-person" aria-hidden="true"></i> ';
      const text = document.createElement('span'); text.textContent = request.assignedTechnician;
      technician.appendChild(text); article.querySelector('.service-meta').appendChild(technician);
    }
    if (isNew) article.classList.add('is-new-request');
    list.prepend(article);
  }

  requests.slice().reverse().forEach(req => addRequestCard(req, req.id === params.get('submitted')));
  if (params.get('submitted')) {
    const request = requests.find(req => req.id === params.get('submitted'));
    if (request) {
      const success = document.createElement('div');
      success.className = 'hm-request-confirmation';
      const message = request.routeType === 'authorized-center'
        ? 'Your request was sent to the ' + request.brand + ' authorized agent. The center will verify coverage and assign its technician.'
        : 'Your request was sent to ' + (request.assignedTechnician || 'the selected independent technician') + '. You can follow its status below.';
      success.innerHTML = '<i class="bi bi-check-circle-fill" aria-hidden="true"></i><div><strong>Request sent</strong><p></p></div>';
      success.querySelector('p').textContent = message;
      const header = document.querySelector('.page-header');
      if (header) header.insertAdjacentElement('afterend', success);
      window.history.replaceState({}, '', location.pathname);
    }
  }
})();
