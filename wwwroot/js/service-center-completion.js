(function () {
  const form = document.getElementById('centerCompletionForm');
  if (!form) return;
  const params = new URLSearchParams(location.search);
  const request = params.get('request') || document.getElementById('centerRequest')?.value || 'HM-212';
  const brand = params.get('brand') || '';
  const device = params.get('device') || document.getElementById('centerDevice')?.value || 'Equipment';
  const center = params.get('center') || '';
  const origin = params.get('origin') || 'individual';

  form.addEventListener('submit', function (event) {
    event.preventDefault();
    const report = {
      request,
      brand,
      device,
      center,
      origin,
      problem: document.getElementById('centerFault')?.value.trim() || '',
      work: document.getElementById('centerWork')?.value.trim() || '',
      parts: document.getElementById('centerParts')?.value.trim() || '',
      tested: true,
      savedAt: new Date().toISOString()
    };
    let reports = [];
    try { reports = JSON.parse(localStorage.getItem('homemind-service-center-reports') || '[]'); }
    catch (_) { reports = []; }
    reports.push(report);
    localStorage.setItem('homemind-service-center-reports', JSON.stringify(reports));

    const next = new URLSearchParams({
      source: origin,
      center,
      brand,
      device,
      location: params.get('location') || '',
      request,
      completed: '1'
    });
    window.location.href = '/service-center-requests?' + next.toString() + '#request-completed';
  });
})();
