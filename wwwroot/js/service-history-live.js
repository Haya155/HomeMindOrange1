(() => {
 if (window.hmServiceHistoryLive) return;
 window.hmServiceHistoryLive = true;
 const ar = document.documentElement.lang.toLowerCase().startsWith('ar');
 const labels = {
 Pending:['Awaiting technician acceptance','بانتظار قبول الفني'], Assigned:['Accepted — inspection and estimate pending','مقبول — بانتظار الفحص والتقدير'],
 WaitingApproval:['Awaiting estimate approval','بانتظار الموافقة على التقدير'], EstimateApproved:['Estimate approved — awaiting repair','التقدير موافق عليه — بانتظار بدء الإصلاح'],
 EstimateRejected:['Estimate rejected — awaiting revision','التقدير مرفوض — بانتظار التعديل'], InProgress:['Repair in progress','الإصلاح جارٍ'], RepairStarted:['Repair in progress','الإصلاح جارٍ'],
 WarrantyAssigned:['Assigned — awaiting warranty service','تم التعيين — بانتظار بدء الصيانة'],
 AwaitingTechnicianSignature:['Payment verified — awaiting technician signature','تم الدفع — بانتظار توقيع الفني'],
 AwaitingCashConfirmation:['Awaiting technician cash confirmation','بانتظار تأكيد الاستلام وتوقيع الفني'],
 AwaitingPayment:['Repair finished — awaiting payment confirmation','انتهى الإصلاح — بانتظار تأكيد الدفع'], Completed:['Completed','مكتمل'], Cancelled:['Cancelled','ملغى'], Rejected:['Declined by technician','رفضه الفني'], Escalated:['Escalated','تم التصعيد'],
 OnTheWay:['On the way (earlier update)','الفني في الطريق (تحديث سابق)'], Arrived:['Arrived (earlier update)','وصول الفني (تحديث سابق)']
 };
 const label = s => labels[s]?.[ar ? 1 : 0] || s;
 const init = () => {
  // Keep Bootstrap overlays outside transformed page containers, without cloning content.
  document.querySelectorAll('.modal[id^="requestDetails-"]').forEach(m => document.body.appendChild(m));
  document.addEventListener('show.bs.modal', e => {
   if (!e.target.matches('.modal[id^="requestDetails-"]')) return;
   document.querySelectorAll('.modal[id^="requestDetails-"].show').forEach(m => {
    if (m !== e.target) window.bootstrap?.Modal.getInstance(m)?.hide();
   });
  });
  const active = document.getElementById('hm-live-active'), form = document.getElementById('hm-live-new');
  if (active && form) {
   const select = t => { active.hidden=t!=='active'; form.hidden=t!=='new'; document.querySelectorAll('[data-live-tab]').forEach(b => { b.classList.toggle('selected',b.dataset.liveTab===t); b.setAttribute('aria-pressed',String(b.dataset.liveTab===t)); }); };
   document.querySelectorAll('[data-live-tab]').forEach(b => b.addEventListener('click',()=>select(b.dataset.liveTab))); select(form.dataset.default);
  }
 };
 let busy = false;
 function refreshPage(id) {
  const shown = document.querySelector('.modal[id^="requestDetails-"].show');
  if (shown) { const url = new URL(location.href); url.searchParams.set('details', shown.id.replace('requestDetails-', '')); location.replace(url.href); }
  else location.reload();
 }
 async function refresh() {
  if (busy || document.hidden) return;
  busy = true;
  try {
   const ids = [...new Set([...document.querySelectorAll('[data-live-status]')].map(e => e.dataset.liveStatus))];
   let changed = null;
   await Promise.all(ids.map(async id => {
    try {
     const res = await fetch('/services-history/tracking/' + encodeURIComponent(id), {cache:'no-store'});
     if (!res.ok) return;
     const d = await res.json();
     const row = document.querySelector('[data-service-id="' + id + '"][data-live-version]');
     if (row && d.version && row.dataset.liveVersion !== d.version) changed = id;
     document.querySelectorAll('[data-live-status="' + id + '"]').forEach(e => e.textContent = label(d.stage || d.status));
     document.querySelectorAll('[data-live-history="' + id + '"]').forEach(list => list.replaceChildren(...(d.history || []).map(h => {
      const li=document.createElement('li'), strong=document.createElement('strong'), time=document.createElement('small');
      strong.textContent=label(h.status); time.textContent=new Date(h.time).toLocaleString(ar?'ar-JO':'en-GB',{timeZone:'Asia/Amman'}); li.append(strong,time); return li;
     })));
    } catch {}
   }));
   // Update buttons, invoice data, counts and list membership together. Do not discard an edited form.
   const dirty = [...document.querySelectorAll('textarea, input:not([type="hidden"]):not([type="checkbox"]):not([type="radio"])')].some(e => e.value !== e.defaultValue);
   if (changed && !dirty) refreshPage(changed);
  } finally { busy = false; }
 }
 if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', () => { init(); refresh(); }); else { init(); refresh(); }
 document.addEventListener('shown.bs.modal', refresh); setInterval(refresh, 10000);
})();
