/*
 * HOMEmind - "what happens next" for a request (front-end demo)
 *
 * Used by the service details view on services-history.html.
 * Given a status code it returns the title, text and buttons the customer sees.
 * In the real app the same rules run on the server and the buttons call the API.
 */
(function () {
  'use strict';
  const R = window.HM_RULES;
  if (!R) return;

  const q = o => Object.keys(o).map(k => k + '=' + encodeURIComponent(o[k])).join('&');
  const link = (label, href, kind, extra) => ({ label: label, href: href || '', kind: kind || '', extra: extra || '' });

  function nextFor(st) {
    const dev = { request: st.id, equipment: st.device };
    const estimateHref = '/estimate-approval?' + q(Object.assign({ total: 35, technician: st.technician || 'Ahmad Khalil' }, dev, st.company ? { source: 'company' } : {}));
    const again = '/live-dispatch?' + q({ continue: 1, request: st.id, device: st.device });
    const reportHref = '/report-problem?' + q({ request: st.id, device: st.device });
    const N = {
      new: ['', 'Your request was received', 'HOMEmind is sending it to the right provider.', [link('Cancel request (free)', '', 'danger', 'cancelled')]],
      matching: ['', 'Waiting for the technician to accept',
        'The technician you chose has ' + R.providerResponseMinutes + ' minutes to accept. If there is no answer you can choose another technician.',
        [link('Cancel request (free)', '', 'danger', 'cancelled')]],
      no_provider_found: ['warn', 'The technician did not accept',
        'The technician declined or did not answer in time. Choose another available technician, or cancel at no cost.',
        [link('Choose another technician', again, 'primary'), link('Cancel request', '', 'danger', 'cancelled')]],
      center_review: ['', 'The center is checking your warranty',
        'The authorized agent answers within ' + R.centerResponseHours + ' hours. If it does not, you can continue with an independent technician.',
        [link('Cancel request (free)', '', 'danger', 'cancelled')]],
      center_assigned: ['ok', 'A center technician is assigned',
        'Covered repairs are free for you and are never paid through HOMEmind. If the fault is not covered, the center tells you first.', []],
      unable_to_resolve: ['warn', 'Choose an independent technician',
        'The center could not solve it, or the fault is not covered. With your approval the center notes are shared with the technician you choose. You then pay that technician for the repair.',
        [link('Choose an independent technician', again, 'primary'), link('Close request', '', 'danger', 'cancelled')]],
      accepted: ['ok', 'The technician accepted',
        'The technician inspects the equipment and sends an estimate. Nothing starts before you approve it.', []],
      estimate_sent: st.awaitingManager
        ? ['warn', 'Waiting for your manager\u2019s approval', 'The estimate is above ' + R.companyApprovalThresholdJOD + ' JOD, so your company manager must approve it before the technician can start.', []]
        : ['warn', 'Review the estimate',
           'The technician sent an estimate. It is valid for ' + R.estimateValidHours + ' hours. The final invoice cannot be more than ' + R.invoiceOverEstimatePercent + '% above it.',
           [link('Review estimate', estimateHref, 'primary')]],
      estimate_approved: ['ok', 'Estimate approved', 'The technician can start the repair. You will be asked to confirm when it is done.', []],
      estimate_rejected: ['danger', 'Estimate rejected',
        'The technician was told. You can wait for a new estimate, or cancel at no cost.',
        [link('Cancel request', '', 'danger', 'cancelled')]],
      in_progress: ['', 'Work in progress', 'The technician is repairing the equipment. You will confirm the result when it is finished.', []],
      waiting_parts: ['warn', 'Waiting for spare parts', 'The technician is waiting for a part. You will be told when the work continues.', []],
      completed: st.route === 'center'
        ? ['ok', 'Warranty repair completed', 'The center recorded the result. Nothing to pay. Please rate the service.', [link('Rate the service', '/rate-technician', 'primary')]]
        : ['warn', 'Confirm the work and pay the technician',
           'Check the invoice, confirm the work is done, then pay the technician directly (cash or CliQ). HOMEmind does not hold the money.',
           [link('Review invoice & pay', '/invoice-payment?' + q({ serviceId: st.id, equipment: st.device, invoiceTotal: '40.00', estimate: '35.00' }), 'primary'),
            link('Report a problem', reportHref)]],
      payment_reported: ['warn', 'Waiting for the technician to confirm', 'The technician confirms they received your payment. Then the request is closed and you can rate it.', []],
      paid: ['ok', 'Payment confirmed', 'Thank you. Please rate the technician. If something is wrong you can report a problem for ' + R.problemReportDays + ' days at no cost.',
        [link('Rate the technician', '/rate-technician', 'primary'), link('Report a problem', reportHref)]],
      rated: ['ok', 'Request closed', 'You can still report a problem within ' + R.problemReportDays + ' days of completion.', [link('Report a problem', reportHref)]],
      cancelled: ['danger', 'Request cancelled', 'No cost to you. The reason is saved with the request.', [link('Request service again', '/live-dispatch', 'primary')]],
      problem_reported: ['warn', 'Your problem report is open', 'The provider and HOMEmind support were notified. The report is handled on this same request at no cost within ' + R.problemReportDays + ' days of completion.', []]
    };
    return N[st.status] || N.new;
  }

  window.HM_TRACK = { nextFor: nextFor };
})();
