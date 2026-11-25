/*
 * Service details view inside services-history.html
 *
 *   ?serviceId=<card id or request id>            open a service
 *   &status=<code> &route=independent|center      (demo) override the status shown
 *   &device=&brand=&technician=&awaiting=manager  (demo) extra context
 *
 * The timeline and the "what happens next" box come from js/request-status.js
 * and js/request-actions.js, so every page uses the same status model.
 */
(function () {
  const params = new URLSearchParams(window.location.search);
  const serviceId = params.get('serviceId') || params.get('request');
  const view = document.getElementById('serviceTrackingView');
  if (!serviceId || !view) return;
  const S = window.HM_STATUS, TRACK = window.HM_TRACK;

  const main = document.querySelector('.main-content');
  const stats = document.querySelector('.stats-grid');
  const sections = document.querySelectorAll('.main-content > .section-block');
  const pageHeader = document.querySelector('.page-header');
  const backUrl = '/services-history';

  let requests = [];
  try {
    const parsed = JSON.parse(localStorage.getItem('homemindServiceRequests') || '[]');
    requests = Array.isArray(parsed) ? parsed : [];
  } catch (_) { requests = []; }

  const liveRequest = requests.find(item => String(item.id) === serviceId);
  const staticCard = Array.from(document.querySelectorAll('.service-card[data-service-id]'))
    .find(card => card.dataset.serviceId === serviceId || (card.querySelector('.device-name') && card.querySelector('.device-name').textContent.indexOf(serviceId) >= 0));
  const overrideStatus = params.get('status');

  let data;
  if (liveRequest) {
    const date = liveRequest.preferredDate || liveRequest.createdAt || '';
    data = {
      id: liveRequest.id,
      name: liveRequest.device || 'Service Request',
      device: [liveRequest.brand, liveRequest.location].filter(Boolean).join(' · '),
      type: liveRequest.serviceType || 'Repair',
      statusText: liveRequest.statusCode || liveRequest.status || 'Request received',
      route: liveRequest.routeType === 'authorized-center' ? 'center' : 'independent',
      date: formatDate(date),
      technician: liveRequest.assignedTechnician || (liveRequest.routeType === 'authorized-center' ? 'To be assigned by agent' : liveRequest.provider || 'Awaiting technician confirmation'),
      provider: liveRequest.provider || (liveRequest.routeType === 'authorized-center' ? 'Authorized agent' : 'Independent technician'),
      cost: liveRequest.finalCost ? liveRequest.finalCost + ' JOD' : 'To be confirmed after inspection',
      issue: liveRequest.issue || 'No issue description provided',
      warranty: liveRequest.warrantyStatus === 'active' ? 'Active' : 'Expired',
      company: liveRequest.customerType === 'company'
    };
  } else if (staticCard) {
    const meta = Array.from(staticCard.querySelectorAll('.service-meta > span'))
      .map(node => node.textContent.replace(/\s+/g, ' ').trim()).filter(Boolean);
    const status = staticCard.querySelector('.service-info .status') ? staticCard.querySelector('.service-info .status').textContent.replace(/\s+/g, ' ').trim() : 'Request received';
    const device = staticCard.querySelector('.device-name') ? staticCard.querySelector('.device-name').textContent.replace(/\s+/g, ' ').trim() : '';
    const cost = staticCard.querySelector('.price') ? staticCard.querySelector('.price').textContent.replace(/\s+/g, ' ').trim() : 'To be confirmed';
    const reqMatch = device.match(/HM-\d+/);
    data = {
      id: reqMatch ? reqMatch[0] : serviceId,
      name: staticCard.querySelector('.service-info h3') ? staticCard.querySelector('.service-info h3').textContent.trim() : 'Service Request',
      device: device,
      type: meta[0] || 'Service',
      statusText: status,
      route: 'independent',
      date: meta[1] || 'Not specified',
      technician: meta[2] || (status.toLowerCase().indexOf('finding') >= 0 ? 'Not assigned yet' : 'Not recorded'),
      provider: 'Service provider',
      cost: cost,
      issue: 'See the service notes and provider updates for this request.',
      warranty: 'See device warranty record',
      company: false
    };
  } else if (overrideStatus) {
    data = {
      id: serviceId, name: params.get('device') || 'Service Request',
      device: [params.get('brand'), params.get('equipment')].filter(Boolean).join(' · '),
      type: 'Repair', statusText: overrideStatus, route: params.get('route') === 'center' ? 'center' : 'independent',
      date: 'Not specified', technician: params.get('technician') || 'Not recorded', provider: 'Service provider',
      cost: params.get('total') ? params.get('total') + ' JOD (estimate)' : 'To be confirmed', issue: 'See the service notes and provider updates for this request.',
      warranty: 'See device warranty record', company: params.get('source') === 'company'
    };
  } else {
    data = null;
  }

  function formatDate(value) {
    if (!value) return 'Not specified';
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' });
  }
  function node(tag, cls, text) {
    const el = document.createElement(tag);
    if (cls) el.className = cls;
    if (text !== undefined) el.textContent = text;
    return el;
  }

  if (stats) stats.hidden = true;
  sections.forEach(section => { section.hidden = true; });
  if (main) main.classList.add('is-service-tracking');
  view.hidden = false;

  if (pageHeader) {
    const label = pageHeader.querySelector('.page-label');
    const heading = pageHeader.querySelector('h1');
    const description = pageHeader.querySelector('.page-description');
    const action = pageHeader.querySelector('.primary-button');
    if (label) label.textContent = 'SERVICE DETAILS';
    if (heading) heading.textContent = data ? data.name + ' Service' : 'Service not found';
    if (description) description.textContent = data ? 'Follow the progress and details of this service request.' : 'This service request could not be found.';
    if (action) {
      action.href = backUrl;
      action.innerHTML = '<i class="bi bi-arrow-left" aria-hidden="true"></i> Back to Services';
    }
  }

  const back = node('a', 'hm-tracking-back', '\u2190 Back to Services');
  back.href = backUrl;
  view.appendChild(back);
  if (!data) {
    view.appendChild(node('p', 'hm-tracking-empty', 'The selected service is not available in your current service history.'));
    return;
  }

  const state = {
    id: data.id, device: data.name,
    route: params.get('route') ? (params.get('route') === 'center' ? 'center' : 'independent') : (['center_review', 'center_assigned', 'unable_to_resolve'].indexOf(S.toCode(overrideStatus || data.statusText)) >= 0 ? 'center' : data.route),
    status: S.toCode(overrideStatus || data.statusText), technician: params.get('technician') || '',
    awaitingManager: params.get('awaiting') === 'manager', company: data.company || params.get('source') === 'company'
  };

  const panel = node('div', 'hm-tracking-panel');
  view.appendChild(panel);

  function render() {
    panel.innerHTML = '';
    const top = node('div', 'hm-tracking-top');
    const icon = node('span', 'hm-tracking-icon');
    icon.innerHTML = '<i class="bi bi-tools" aria-hidden="true"></i>';
    const summary = node('div', 'hm-tracking-summary');
    summary.append(node('span', 'hm-tracking-label', state.route === 'center' ? 'WARRANTY SERVICE \u00B7 CURRENT STATUS' : 'CURRENT STATUS'), node('h2', '', S.label(state.status)), node('p', '', data.device));
    const badge = node('span', 'hm-tracking-badge', state.route === 'center' ? 'Nothing to pay' : 'Pay the technician directly');
    top.append(icon, summary, badge);
    panel.appendChild(top);

    // what happens next
    const n = TRACK ? TRACK.nextFor(state) : ['', S.label(state.status), '', []];
    const next = node('div', 'wf-card next-box' + (n[0] ? ' ' + n[0] : ''));
    next.append(node('p', 'wf-eyebrow', 'What happens next'), node('h2', '', n[1]));
    if (n[2]) next.appendChild(node('p', '', n[2]));
    if (n[3].length) {
      const actions = node('div', 'wf-actions');
      n[3].forEach(function (a) {
        if (a.href) {
          const el = node('a', 'wf-btn' + (a.kind ? ' ' + a.kind : ''), a.label); el.href = a.href; actions.appendChild(el);
        } else {
          const el = node('button', 'wf-btn' + (a.kind ? ' ' + a.kind : ''), a.label); el.type = 'button';
          el.addEventListener('click', function () { if (a.extra) { state.status = a.extra; render(); } });
          actions.appendChild(el);
        }
      });
      next.appendChild(actions);
    }
    panel.appendChild(next);

    // timeline
    panel.appendChild(node('h3', 'hm-tracking-section-title', 'Service progress'));
    const flow = S.FLOWS[state.route] || S.FLOWS.independent;
    let idx = S.stageIndex(state.route, state.status);
    if (state.status === 'paid') idx = Math.min(idx + 1, flow.length - 1);
    const stuck = ['no_provider_found', 'unable_to_resolve', 'estimate_rejected', 'estimate_sent', 'payment_reported', 'waiting_parts'].indexOf(state.status) >= 0;
    const timeline = node('div', 'hm-tracking-timeline');
    flow.forEach(function (stage, i) {
      const cancelled = state.status === 'cancelled';
      const done = !cancelled && (i < idx || (state.status === 'rated' && i <= idx));
      const current = !cancelled && !done && i === idx;
      const item = node('div', 'hm-tracking-step' + (done || current ? ' is-done' : '') + (current ? ' is-current' : '') + (current && stuck ? ' is-stuck' : ''));
      item.title = stage[2];
      item.append(node('span', 'hm-tracking-step-mark', done ? '\u2713' : (current && stuck ? '!' : String(i + 1))), node('span', 'hm-tracking-step-name', stage[1]));
      timeline.appendChild(item);
    });
    panel.appendChild(timeline);

    panel.appendChild(node('h3', 'hm-tracking-section-title', 'Request details'));
    const details = node('div', 'hm-tracking-details');
    [
      ['Device', data.name], ['Service type', data.type], ['Provider', data.provider],
      ['Technician', data.technician], ['Request date', data.date], ['Cost', data.cost],
      ['Warranty', data.warranty], ['Problem', data.issue]
    ].forEach(function (pair) {
      const item = node('div', 'hm-tracking-detail');
      item.append(node('span', '', pair[0]), node('strong', '', pair[1] || 'Not available'));
      details.appendChild(item);
    });
    panel.appendChild(details);

    const rules = node('ul', 'rule-list');
    rules.style.marginTop = '18px';
    ['Cancelling is free until a provider is on the way. After that the cancellation is recorded with its reason.',
     'Warranty repairs at an authorized agent are free for you when covered and are never paid through HOMEmind.',
     'Independent technicians are paid by you directly after you confirm the work. HOMEmind does not hold the money.',
     'After the work you can report a problem for 14 days. It reopens the same request at no cost.'].forEach(function (t) {
      const li = document.createElement('li');
      li.innerHTML = '<i class="bi bi-check2-circle" aria-hidden="true"></i><span></span>';
      li.lastChild.textContent = t;
      rules.appendChild(li);
    });
    panel.appendChild(rules);
  }

  render();
})();
