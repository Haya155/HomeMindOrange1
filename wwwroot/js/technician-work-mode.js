(function () {
  const params = new URLSearchParams(location.search);
  const source = params.get('source');
  if (!['service-center', 'company', 'individual'].includes(source)) return;

  const stack = document.getElementById('accepted-request-preview');
  if (!stack) return;
  const targetSelector = source === 'service-center'
    ? '#center-warranty-job'
    : source === 'company'
      ? '.company-independent-job'
      : '.individual-direct-job';
  const target = stack.querySelector(targetSelector);
  if (!target) return;

  Array.from(stack.querySelectorAll(':scope > article.job-card')).forEach(card => {
    card.hidden = card !== target;
  });

  const device = params.get('device') || 'Equipment';
  const brand = params.get('brand') || '';
  const issue = params.get('issue') || 'Maintenance request';
  const place = params.get('location') || 'Amman';
  const request = params.get('request') || 'HM-405';
  const technician = params.get('technician') || params.get('staff') || '';
  const center = params.get('center') || 'Authorized Agent';

  const title = target.querySelector('h3');
  if (title) {
    title.textContent = (source === 'service-center' && brand ? brand + ' ' : '') + device + ' ';
    const badge = document.createElement('span');
    badge.className = 'badge ' + (source === 'service-center' ? 'badge-progress' : 'badge-new');
    badge.textContent = source === 'service-center' ? 'Warranty service' : 'Accepted request';
    title.appendChild(badge);
  }
  const description = target.querySelector('p');
  if (description) {
    description.textContent = source === 'service-center'
      ? 'Assigned by ' + center + '. ' + issue + '. Complete the warranty work and test the device.'
      : issue + '. Complete the repair, test the device, and record the work.';
  }
  const meta = target.querySelector('small');
  if (meta) {
    meta.textContent = source === 'service-center'
      ? 'Assigned to: ' + (technician || 'Center technician') + ' · ' + place
      : (source === 'company' ? 'Company request' : 'Customer request') + ' · ' + place + (technician ? ' · ' + technician : '');
  }
  const map = target.querySelector('a[href*="google.com/maps"]');
  if (map) map.href = 'https://www.google.com/maps/search/?api=1&query=' + encodeURIComponent(place + ', Amman, Jordan');
  const complete = target.querySelector('a[href*="completion"]');
  if (complete) {
    const next = new URLSearchParams({
      source,
      origin: params.get('origin') || '',
      request,
      device,
      brand,
      issue,
      location: place,
      technician,
      center
    });
    complete.href = (source === 'service-center' ? '/service-center-completion' : '/service-completion') + '?' + next.toString();
  }

  const heading = document.querySelector('.topbar-title h1');
  if (heading) heading.textContent = source === 'service-center' ? 'Assigned Warranty Service' : 'Accepted Service Request';
  const summary = document.querySelector('.active-summary');
  if (summary) summary.innerHTML = '<span class="badge badge-progress">Assigned service</span><strong>1 active service</strong>';
  const note = document.querySelector('.location-note');
  if (note) {
    note.innerHTML = source === 'service-center'
      ? '<i class="bi bi-shield-check" aria-hidden="true"></i><div>Complete the warranty service assigned by your agent and record the result.</div>'
      : '<i class="bi bi-geo-alt" aria-hidden="true"></i><div>Open the location, complete the repair, and record the work when finished.</div>';
  }
})();
