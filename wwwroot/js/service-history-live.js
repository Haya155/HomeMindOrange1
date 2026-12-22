(() => {
 const ar = document.documentElement.lang.toLowerCase().startsWith('ar');
 const labels={Pending:['Pending','قيد الانتظار'],Assigned:['Assigned','تم تعيين الفني'],OnTheWay:['On the way','الفني في الطريق'],Arrived:['Arrived','وصل الفني'],RepairStarted:['Repair started','بدأ الإصلاح'],InProgress:['In progress','قيد الإصلاح'],EstimateApproved:['Estimate approved – awaiting repair','تمت الموافقة على السعر – بانتظار بدء الإصلاح'],WaitingApproval:['Waiting for approval','بانتظار الموافقة'],Completed:['Completed','مكتملة'],Cancelled:['Cancelled','ملغاة'],Escalated:['Escalated','تم التصعيد'],Paid:['Paid','مدفوعة']};
 const label=s=>labels[s]?.[ar?1:0]||s;
 const init=()=>{
  document.querySelectorAll('.modal[id^="requestDetails-"]').forEach(m=>document.body.appendChild(m));
  const active=document.getElementById('hm-live-active'), form=document.getElementById('hm-live-new');
  if(active&&form){const select=t=>{active.hidden=t!=='active';form.hidden=t!=='new';document.querySelectorAll('[data-live-tab]').forEach(b=>{b.classList.toggle('selected',b.dataset.liveTab===t);b.setAttribute('aria-pressed',String(b.dataset.liveTab===t));});};document.querySelectorAll('[data-live-tab]').forEach(b=>b.addEventListener('click',()=>select(b.dataset.liveTab)));select(form.dataset.default);}
 };
 if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',init);else init();
 let busy=false;
 async function refresh(){if(busy||document.hidden)return;busy=true;try{const ids=[...new Set([...document.querySelectorAll('[data-live-status]')].map(e=>e.dataset.liveStatus))];await Promise.all(ids.map(async id=>{try{const res=await fetch('/services-history/tracking/'+encodeURIComponent(id),{cache:'no-store'});if(!res.ok)return;const d=await res.json();const history=d.history||[];const last=history[history.length-1]?.status;const visit=[...history].reverse().find(h=>['OnTheWay','Arrived','RepairStarted'].includes(h.status))?.status;const status=d.status==='Assigned'&&['OnTheWay','Arrived'].includes(visit)?visit:d.status==='InProgress'?(visit==='RepairStarted'?'RepairStarted':'EstimateApproved'):d.status;document.querySelectorAll('[data-live-status="'+id+'"]').forEach(e=>e.textContent=label(status));document.querySelectorAll('[data-live-history="'+id+'"]').forEach(list=>list.replaceChildren(...history.map(h=>{const li=document.createElement('li');const strong=document.createElement('strong');strong.textContent=label(h.status);const time=document.createElement('small');time.textContent=new Date(h.time).toLocaleString(ar?'ar-JO':'en-GB',{timeZone:'Asia/Amman'});li.append(strong,time);return li;})));}catch{}}));}finally{busy=false;}}
 document.addEventListener('shown.bs.modal',refresh);refresh();setInterval(refresh,10000);
})();
