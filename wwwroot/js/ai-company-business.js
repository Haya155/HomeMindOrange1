(() => {
 const form=document.getElementById('companyBusinessAiForm'); if(!form)return;
 const button=form.querySelector('button[type=submit]'), status=document.getElementById('companyBusinessAiStatus'), answer=document.getElementById('companyBusinessAiAnswer');
 let access=null, busy=false;
 function update(){button.disabled=busy||!access?.hasAdvancedAccess||access.remaining<=0;status.textContent=busy?'Analyzing company data…':!access?'Checking AI access…':!access.hasAdvancedAccess?'Premium access required.':access.remaining<=0?'Daily message limit reached.':'Business AI available.';}
 window.addEventListener('hm-ai-status',e=>{access=e.detail;update();});
 form.addEventListener('submit',async e=>{e.preventDefault();if(button.disabled||busy)return;busy=true;update();answer.textContent='';try{const response=await fetch(form.action,{method:'POST',body:new FormData(form),credentials:'same-origin'});const data=await response.json();answer.textContent=data.answer||'Unable to analyze company data.';}catch{answer.textContent='Unable to analyze company data. Try again.';}finally{busy=false;access=null;update();window.dispatchEvent(new Event('hm-ai-usage-changed'));}});
 update();
})();
