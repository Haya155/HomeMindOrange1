/*
 * HOMEmind - estimate flow (front-end demo)
 *
 *  - technician "Send estimate" form: sums parts + labor + other
 *  - customer / company "Review estimate" page: fills the page from the URL,
 *    shows the 10% cap and the company manager-approval rule
 *  - technician "Complete service" form: blocks a final invoice above the cap
 *  - technician "Active Services": confirmation banner after an estimate is sent
 *
 * The URL parameters stand in for the API response (GET /api/requests/{id}/estimate).
 */
(function () {
  'use strict';
  const RULES = window.HM_RULES || { invoiceOverEstimatePercent: 10, companyApprovalThresholdJOD: 100, estimateValidHours: 48 };
  const params = new URLSearchParams(location.search);
  const money = n => (Number(n) || 0).toFixed(2);
  const $ = id => document.getElementById(id);
  const capOf = estimate => Math.round(estimate * (1 + RULES.invoiceOverEstimatePercent / 100) * 100) / 100;

  /* ---- 1. technician: create the estimate ---- */
  const estimateForm = $('estimateForm');
  if (estimateForm) {
    const parts = $('estParts'), labor = $('estLabor'), other = $('estOther');
    const totalEl = $('estTotalText'), totalInput = $('estTotalInput'), capEl = $('estCapText');
    if (params.get('request') && $('estServiceId')) $('estServiceId').value = params.get('request');
    if (params.get('device') && $('estEquipment')) {
      const select = $('estEquipment');
      const found = Array.from(select.options).find(o => o.textContent.trim().toLowerCase() === params.get('device').toLowerCase());
      if (found) select.value = found.value;
    }
    const recalc = function () {
      const total = (Number(parts.value) || 0) + (Number(labor.value) || 0) + (Number(other.value) || 0);
      totalEl.textContent = money(total) + ' JOD';
      totalInput.value = money(total);
      capEl.textContent = money(capOf(total)) + ' JOD';
    };
    [parts, labor, other].forEach(i => i.addEventListener('input', recalc));
    recalc();
    estimateForm.addEventListener('submit', function (e) {
      if (Number(totalInput.value) <= 0) {
        e.preventDefault();
        const msg = $('estError');
        if (msg) { msg.textContent = 'Enter at least one cost before sending the estimate.'; msg.classList.add('show'); }
      }
    });
  }

  /* ---- 2. customer / company: review the estimate ---- */
  const approveForm = $('approveForm');
  if (approveForm) {
    const source = params.get('source') === 'company' ? 'company' : 'individual';
    const total = Number(params.get('total')) || 35;
    const set = (id, v) => { const el = $(id); if (el && v) el.textContent = v; };
    set('estEquipment', (params.get('equipment') || 'Air Conditioner') + ' · Repair');
    set('estRequestId', params.get('request') || 'HM-205');
    set('estTechnician', params.get('technician') || 'Ahmad Khalil');
    set('estDiagnosis', params.get('diagnosis'));
    set('estWork', params.get('work'));
    set('estTotalCell', money(total) + ' JOD');
    set('estPartsCell', money(Number(params.get('parts')) || Math.round(total * 0.4 * 100) / 100) + ' JOD');
    set('estLaborCell', money(Number(params.get('labor')) || Math.round(total * 0.6 * 100) / 100) + ' JOD');
    set('estCap', money(capOf(total)) + ' JOD');
    set('estPercent', String(RULES.invoiceOverEstimatePercent));
    set('estValidHours', RULES.estimateValidHours + ' hours');
    if ($('estReqInput')) $('estReqInput').value = params.get('request') || 'HM-205';
    if ($('estDeviceInput')) $('estDeviceInput').value = params.get('equipment') || 'Air Conditioner';
    if ($('estTotalInput2')) $('estTotalInput2').value = money(total);
    const back = document.querySelector('.page-header .back-button');
    if (source === 'company') {
      document.querySelectorAll('.company-only').forEach(el => el.hidden = false);
      if ($('estRoute')) $('estRoute').value = 'independent';
      if ($('estSource')) $('estSource').value = 'company';
      if (back) back.href = '/company-requests';
      const needManager = total > RULES.companyApprovalThresholdJOD;
      set('estThreshold', String(RULES.companyApprovalThresholdJOD));
      if (needManager) {
        $('managerBox').classList.add('show');
        const btn = $('approveBtn');
        btn.value = 'estimate_sent';
        btn.innerHTML = '<i class="bi bi-person-check" aria-hidden="true"></i> Send for manager approval';
        const hidden = document.createElement('input');
        hidden.type = 'hidden'; hidden.name = 'awaiting'; hidden.value = 'manager';
        approveForm.appendChild(hidden);
      }
    }
  }

  /* ---- 3. technician: the final invoice may not exceed estimate + 10% ---- */
  const invoiceTotal = $('invoiceTotal');
  if (invoiceTotal && $('capEstimate')) {
    const estimate = Number(params.get('estimate')) || 40;
    const max = capOf(estimate);
    $('capEstimate').textContent = money(estimate);
    $('capMax').textContent = money(max);
    $('capPercent').textContent = String(RULES.invoiceOverEstimatePercent);
    const revise = $('capRevise');
    if (revise) revise.href = '/service-estimate?request=' + encodeURIComponent(params.get('request') || '');
    const estimateField = $('estimateParam');
    if (estimateField) estimateField.value = money(estimate);
    const form = invoiceTotal.closest('form');
    form.addEventListener('submit', function (e) {
      if (Number(invoiceTotal.value) > max) {
        e.preventDefault();
        const err = $('capError');
        err.innerHTML = 'The invoice (' + money(invoiceTotal.value) + ' JOD) is above the allowed maximum of ' + money(max) + ' JOD. Send a revised estimate and wait for the customer to approve it.';
        err.classList.add('show');
        err.scrollIntoView({ behavior: 'smooth', block: 'center' });
      }
    });
  }

  /* ---- 4. technician active services: estimate sent banner ---- */
  if (params.get('estimateSent')) {
    const topbar = document.querySelector('.main-content .topbar');
    if (topbar) {
      const banner = document.createElement('div');
      banner.className = 'wf-banner';
      banner.innerHTML = '<i class="bi bi-check-circle-fill" aria-hidden="true"></i><div><strong>Estimate sent for request ' + params.get('estimateSent').replace(/[<>&]/g, '') + '.</strong> The customer has ' + RULES.estimateValidHours + ' hours to answer. You can start the work after the estimate is approved.</div>';
      topbar.insertAdjacentElement('afterend', banner);
    }
  }
})();
