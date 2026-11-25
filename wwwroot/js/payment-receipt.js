(function () {
  const params = new URLSearchParams(window.location.search);
  const serviceId = params.get('serviceId');
  if (!serviceId) return;

  const equipment = params.get('equipment') || 'Equipment';
  const method = params.get('paymentMethod') || 'cash';
  const source = params.get('source') === 'company' ? 'company' : 'individual';
  const back = document.querySelector('.page-header .back-button');
  if (source === 'company' && back) back.href = '/company-requests';
  const amount = Number(params.get('invoiceTotal') || 0);
  const amountText = amount.toFixed(2) + ' JOD';
  const serviceText = equipment + ' · Repair';
  const paymentText = method === 'cliq' ? 'Bank transfer (CliQ)' : 'Cash';

  const setText = (id, value) => {
    const el = document.getElementById(id);
    if (el) el.textContent = value;
  };
  setText('receiptHeading', 'Receipt · ' + serviceId);
  setText('receiptSubtitle', 'Service ' + serviceId + ' · ' + serviceText);
  setText('receiptPaidAmount', 'Payment recorded · ' + amountText);
  setText('receiptPaymentMethod', paymentText);
  setText('receiptService', serviceText);
  setText('receiptPaidBy', paymentText);
  setText('receiptTotal', amountText);
})();
