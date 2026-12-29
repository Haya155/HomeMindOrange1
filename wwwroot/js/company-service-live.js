(() => {
 const cards=[...document.querySelectorAll('[data-company-request]')]; if(!cards.length)return;
 let busy=false, submitting=false;
 const fields=[...document.querySelectorAll('textarea, input:not([type=hidden]), select')];
 const initial=new Map(fields.map(e=>[e,e.value]));
 document.querySelectorAll('form').forEach(f=>f.addEventListener('submit',()=>submitting=true));
 async function refresh(){
 if(busy||submitting||document.hidden)return; busy=true;
 try{
 const results=await Promise.all(cards.map(async c=>{try{const r=await fetch('/company-requests/tracking/'+encodeURIComponent(c.dataset.companyRequest),{cache:'no-store'});return r.ok&&(await r.json()).version!==c.dataset.workflowVersion;}catch{return false;}}));
 const dirty=fields.some(e=>e.value!==initial.get(e));
 if(results.some(Boolean)&&!dirty&&!submitting)location.reload();
 }finally{busy=false;}
 }
 setInterval(refresh,10000);
})();