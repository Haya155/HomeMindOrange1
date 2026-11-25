(function () {
  const params = new URLSearchParams(location.search);
  let source = params.get('source');
  let queuedRequest = null;
  function readRequests() {
    try { const items = JSON.parse(localStorage.getItem('homemindServiceRequests') || '[]'); return Array.isArray(items) ? items : []; }
    catch (_) { return []; }
  }
  if (!source) {
    queuedRequest = readRequests().find(item => item.routeType === 'independent' && item.status === 'Finding an available technician');
    if (queuedRequest) {
      source = queuedRequest.customerType || 'individual';
      params.set('source', source);
      params.set('device', queuedRequest.device || 'Equipment');
      params.set('location', queuedRequest.location || 'Amman');
      params.set('issue', queuedRequest.issue || 'Maintenance request');
      params.set('request', queuedRequest.id || 'HM-000');
      params.set('brand', queuedRequest.brand || '');
      params.set('technician', 'You');
    }
  }
  if (!['company', 'individual'].includes(source)) return;

  const company = source === 'company';
  const device = params.get('device') || (company ? 'Water Pump P-3' : 'Washing Machine');
  const locationName = params.get('location') || (company ? 'Sweifieh Residential' : 'Amman');
  const issue = params.get('issue') || 'Maintenance request';
  const request = params.get('request') || (company ? 'HM-318' : 'HM-405');
  const selectedTechnician = params.get('technician') || 'You';
  const brand = params.get('brand') || '';
  const main = document.querySelector('.main-content');
  const header = main && main.querySelector('.topbar');
  const banner = document.createElement('section');
  banner.className = 'requests-intro company-request-banner';
  banner.innerHTML = '<div class="requests-intro-icon"><i class="bi ' + (company ? 'bi-buildings' : 'bi-person') + '"></i></div><div><h2>' + (company ? 'Company service request' : 'New HOMEmind request') + '</h2><p>Review the problem and location. Accept the request to start the work.</p></div>';
  if (header) header.insertAdjacentElement('afterend', banner);

  const cards = Array.from(document.querySelectorAll('.request-list .request-card'));
  cards.forEach((card, index) => { card.hidden = index !== 0; });
  const card = cards[0];
  if (!card) return;

  const id = card.querySelector('.request-id');
  const title = card.querySelector('h3');
  const description = card.querySelector('.request-description');
  const metadata = card.querySelectorAll('.request-meta span');
  const map = card.querySelector('.view-map-link');
  const accept = card.querySelector('.request-actions .btn-primary-custom');
  const decline = card.querySelector('.request-actions .btn-outline-custom:not(.view-map-link)');
  if (id) id.textContent = 'SERVICE REQUEST · ' + request;
  if (title) {
    title.textContent = device + ' ';
    const badge = document.createElement('span'); badge.className = 'badge badge-new'; badge.textContent = 'New request'; title.appendChild(badge);
  }
  if (description) description.textContent = issue;
  if (metadata[0]) metadata[0].textContent = company ? 'Company request' : 'Customer request';
  if (metadata[1]) metadata[1].textContent = locationName;
  const owner = card.querySelector('.request-meta span:first-child');
  if (owner && selectedTechnician !== 'You') owner.textContent = (company ? 'Company contact' : 'Customer') + ' · ' + selectedTechnician;
  const aiHint = card.querySelector('.ai-hint');
  if (aiHint) aiHint.hidden = true;
  if (map) map.href = 'https://www.google.com/maps/search/?api=1&query=' + encodeURIComponent(locationName + ', Amman, Jordan');
  if (accept) {
    const next = new URLSearchParams({source,device,location:locationName,request,issue,technician:selectedTechnician,brand});
    accept.href = '/technician-active-services?' + next.toString();
    accept.addEventListener('click', function () {
      const items = readRequests();
      const index = items.findIndex(item => item.id === request);
      if (index >= 0) {
        items[index] = { ...items[index], status: 'Accepted by technician', assignedTechnician: selectedTechnician, updatedAt: new Date().toISOString() };
        localStorage.setItem('homemindServiceRequests', JSON.stringify(items));
      }
    });
  }
  if (decline) decline.href = '/technician-dashboard';
})();
