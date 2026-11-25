(function () {
  const params = new URLSearchParams(window.location.search);
  const serviceId = params.get('serviceId');
  if (!serviceId) return;
  const source = params.get('source') === 'company' ? 'company' : 'individual';
  const backLink = document.querySelector('.page-header .back-button');
  if (source === 'company' && backLink) backLink.href = '/company-requests';

  const equipment = params.get('equipment') || 'Equipment';
  const amountRaw = params.get('invoiceTotal') || '';
  const amount = Number(amountRaw);
  const amountText = Number.isFinite(amount) ? amount.toFixed(2) + ' JOD' : 'To be confirmed';
  const work = params.get('workDescription') || 'Completed maintenance service';
  const fault = params.get('faultFound') || '';

  const estimateEl = document.getElementById('invoiceEstimate');
  const estimateParam = Number(params.get('estimate'));
  if (estimateEl && Number.isFinite(estimateParam) && estimateParam > 0) estimateEl.textContent = estimateParam.toFixed(2) + ' JOD';

  const heading = document.getElementById('invoiceHeading');
  const service = document.getElementById('invoiceService');
  const description = document.getElementById('invoiceWorkDescription');
  const total = document.getElementById('invoiceAmount');
  if (heading) heading.textContent = 'Invoice ' + serviceId;
  if (service) service.textContent = equipment + ' · Repair';
  if (description) description.textContent = fault ? fault + ' — ' + work : work;
  if (total) total.textContent = amountText;

  const hidden = {
    invoiceServiceId: serviceId,
    invoiceEquipment: equipment,
    invoiceTotalInput: amountRaw,
    invoiceWorkInput: work
  };
  const sourceInput = document.getElementById('invoiceSource');
  if (sourceInput) sourceInput.value = source;
  Object.entries(hidden).forEach(([id, value]) => {
    const input = document.getElementById(id);
    if (input) input.value = value;
  });
})();
