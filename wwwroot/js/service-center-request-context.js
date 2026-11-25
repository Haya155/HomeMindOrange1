(function () {
  const q = new URLSearchParams(location.search);
  let storedRequest = null;
  function readStoredRequests() {
    try { const items = JSON.parse(localStorage.getItem('homemindServiceRequests') || '[]'); return Array.isArray(items) ? items : []; }
    catch (_) { return []; }
  }
  if (!q.get('source')) {
    const pending = readStoredRequests().find(item => item.routeType === 'authorized-center' && item.status === 'Sent to authorized agent');
    if (pending) {
      storedRequest = pending;
      q.set('source', pending.customerType || 'individual');
      q.set('center', pending.provider || (pending.brand + ' Authorized Agent'));
      q.set('brand', pending.brand || 'Brand');
      q.set('device', pending.device || 'Equipment');
      q.set('issue', pending.issue || 'Reported problem');
      q.set('location', pending.location || 'Amman');
      q.set('request', pending.id || 'HM-000');
    }
  }
  const source = q.get('source');
  if (!['company', 'individual'].includes(source)) return;

  function updateStoredRequest(patch) {
    const items = readStoredRequests();
    const id = q.get('request');
    const index = items.findIndex(item => item.id === id);
    if (index < 0) return;
    items[index] = { ...items[index], ...patch, updatedAt: new Date().toISOString() };
    localStorage.setItem('homemindServiceRequests', JSON.stringify(items));
    storedRequest = items[index];
  }

  const center = q.get('center') || 'Authorized Agent';
  const brand = q.get('brand') || 'Brand';
  const device = q.get('device') || 'Equipment';
  const issue = q.get('issue') || 'Reported problem';
  const request = q.get('request') || 'HM-310';
  const place = q.get('location') || 'Amman';

  const account = document.querySelector('.app-user-copy');
  if (account) {
    const strong = account.querySelector('strong');
    const small = account.querySelector('small');
    if (strong) strong.textContent = center;
    if (small) small.textContent = 'Authorized by ' + brand;
  }

  const requestCard = document.querySelector('.request-card');
  if (requestCard) {
    const id = requestCard.querySelector('.request-id');
    if (id) id.textContent = 'INCOMING REQUEST · ' + request;
    const title = requestCard.querySelector('h3');
    if (title) {
      title.textContent = 'Equipment: ' + device + ' ';
      const badge = document.createElement('span');
      badge.className = 'badge badge-new';
      badge.textContent = 'New';
      title.appendChild(badge);
    }
    const problem = requestCard.querySelector('.request-main p:not(.request-id)');
    if (problem) problem.textContent = 'Problem: ' + issue;
    const customer = requestCard.querySelector('small');
    if (customer) customer.textContent = (source === 'company' ? 'Company request' : 'Customer request') + ' · Warranty Active — Coverage Verification Required';
  }

  const second = document.querySelectorAll('.request-card')[1];
  if (second) second.hidden = true;
  const assigned = document.querySelector('.assign-panel .panel-eyebrow');
  if (assigned) assigned.textContent = 'REQUEST ' + request;
  const centerIntro = document.querySelector('.center-note');
  if (centerIntro) {
    const body = centerIntro.querySelector('div');
    if (body) {
      body.replaceChildren();
      const strong = document.createElement('strong');
      strong.textContent = (source === 'company' ? 'Company' : 'Customer') + ' warranty request.';
      body.append(strong, document.createTextNode(' Review coverage and assign this ' + brand + ' request to a technician from your center staff.'));
    }
  }

  const staffRows = document.querySelectorAll('#staff tbody tr');
  if (brand.toLowerCase() === 'cummins' || brand.toLowerCase() === 'otis') {
    staffRows.forEach((row, index) => {
      const spec = row.children[1];
      if (spec && index === 0) spec.textContent = brand === 'Cummins' ? 'Generators & Power Systems' : 'Elevators & Escalators';
    });
  }

  const unresolvedLink = document.querySelector('#center-result-submitted a');
  const unresolvedSubmit = document.querySelector('#unable-to-resolve a[href="#center-result-submitted"]');
  const unresolvedReason = document.getElementById('center-unresolved-reason');
  if (unresolvedLink) {
    function updateUnresolvedRoute(reason) {
      const finalIssue = reason ? issue + ' — Center result: ' + reason : issue;
      const next = new URLSearchParams({source:source === 'company' ? 'company' : 'individual', brand, device, issue:finalIssue, location:place, request, technician:'You'});
      unresolvedLink.href = '/technician-requests?' + next.toString();
      unresolvedLink.textContent = 'Send to independent network';
    }
    updateUnresolvedRoute('');
    if (unresolvedSubmit) unresolvedSubmit.addEventListener('click', function (event) {
      const reason = unresolvedReason ? unresolvedReason.value.trim() : '';
      if (!reason) {
        event.preventDefault();
        window.alert('Please describe why the agent could not complete the repair.');
        return;
      }
      updateStoredRequest({ status: 'Finding an available technician', routeType: 'independent', provider: 'HOMEmind Independent Technician Network', assignedTechnician: '', centerResult: reason });
      updateUnresolvedRoute(reason);
    });
  }

  const completed = q.get('completed') === '1';
  if (completed) {
    const done = document.getElementById('request-completed');
    if (done) done.hidden = false;
    if (requestCard) requestCard.hidden = true;
    const assignmentPanel = document.querySelector('.assign-panel');
    const unresolvedPanel = document.getElementById('unable-to-resolve');
    if (assignmentPanel) assignmentPanel.hidden = true;
    if (unresolvedPanel) unresolvedPanel.hidden = true;
  }

  const result = document.getElementById('assigned-confirm');
  if (result && !completed) {
    const link = result.querySelector('a');
    const assignButton = document.querySelector('.assign-panel > a.btn-primary-custom[href="#assigned-confirm"]');
    const staffRadios = document.querySelectorAll('input[name="assign-tech"]');
    function assignedUrl(){
      const chosen = document.querySelector('input[name="assign-tech"]:checked');
      const staff = chosen ? chosen.value : (staffRadios[0] ? staffRadios[0].value : 'Center technician');
      const next = new URLSearchParams({source:'service-center',origin:source,brand,device,issue,location:place,request,center,staff});
      return '/technician-active-services?' + next.toString();
    }
    if (link) link.href = assignedUrl();
    if (assignButton) assignButton.addEventListener('click', function(event){
      const chosen = document.querySelector('input[name="assign-tech"]:checked');
      if (!chosen) { event.preventDefault(); window.alert('Please select a technician from your center staff.'); return; }
      const assignedName = chosen.value;
      updateStoredRequest({ status: 'Assigned to center technician', assignedTechnician: assignedName });
      if (link) link.href = assignedUrl();
    });
  }
})();
