(() => {
 const form = document.getElementById('chatForm'), input = document.getElementById('chatInput');
 const device = document.getElementById('chatDevice'), messages = document.getElementById('chatMessages');
 const send = form.querySelector('button[type="submit"]'), clear = document.getElementById('clearChat');
 const welcome = messages.innerHTML;
 let conversationId = null;
 function add(role, text) {
   const row = document.createElement('div'); row.className = 'chat-message ' + role;
   const avatar = document.createElement('div'); avatar.className = 'chat-avatar';
   avatar.innerHTML = role === 'assistant' ? '<span class="hm-chat-bot"><i></i><i></i></span>' : '<i class="bi bi-person-fill"></i>';
   const bubble = document.createElement('div'); bubble.className = 'chat-bubble';
   const name = document.createElement('strong'); name.textContent = role === 'assistant' ? 'HOMEmind AI' : 'You';
   const p = document.createElement('p'); p.textContent = text;
   bubble.append(name,p); row.append(avatar,bubble); messages.append(row); messages.scrollTop = messages.scrollHeight;
   return {p,bubble};
 }
 function reset() { conversationId = null; messages.innerHTML = welcome; input.value = ''; }
 function busy(value) { send.disabled=device.disabled=clear.disabled=value; }
 function serviceLink(bubble, deviceId) {
   const a=document.createElement('a');a.className='chat-service-action';a.textContent='Request a technician';a.href='/company-live-dispatch?deviceId='+deviceId+'&conversationId='+conversationId;a.target='_top';bubble.append(a);
 }
 async function restore(deviceId) {
   busy(true); reset();
   try {
     const response=await fetch('/company-ai-assistant/history'+(deviceId?'?deviceId='+encodeURIComponent(deviceId):''),{cache:'no-store'});
     if(!response.ok) throw Error();
     const result=await response.json();
     if(result.conversationId){conversationId=result.conversationId;device.value=String(result.deviceId);let last;
       for(const m of result.messages) last=add(m.sender==='User'?'user':'assistant',m.content);
       if(result.offerService && last) serviceLink(last.bubble,result.deviceId);
     }
   } catch {add('assistant','Unable to restore your conversation. Reload to try again.');return;}
   finally {busy(false);}
 }
 clear.addEventListener('click',async()=>{
   if(!device.value){reset();return;} busy(true);
   try {const response=await fetch('/company-ai-assistant/new',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':form.querySelector('input[name="__RequestVerificationToken"]').value},body:JSON.stringify({deviceId:Number(device.value),question:'',conversationId:null})});
   if(!response.ok) throw Error(); const result=await response.json();reset();conversationId=result.conversationId;
   } catch {add('assistant','Unable to start a new chat. Try again.');} finally {busy(false);}
 });
 device.addEventListener('change',()=>{if(device.value)restore(device.value);else reset();});
 restore();
 document.querySelectorAll('#chatSuggestions button').forEach(b => b.addEventListener('click',()=>{input.value=b.textContent;input.focus();}));
 form.addEventListener('submit',async e => {
   e.preventDefault(); const question=input.value.trim(); if (!question || send.disabled) return;
   if (!device.value) { add('assistant','Please select your device first.'); return; }
   add('user',question); input.value=''; send.disabled=device.disabled=clear.disabled=true;
   const loading=add('assistant','HOMEmind AI is thinking...');
   try {
     const response=await fetch('/company-ai-assistant/ask',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':form.querySelector('input[name="__RequestVerificationToken"]').value},body:JSON.stringify({question,deviceId:Number(device.value),conversationId})});
     if (!response.ok) throw Error(); const result=await response.json();
     conversationId=result.conversationId; loading.p.textContent=result.answer;
     if(result.offerService) serviceLink(loading.bubble,result.deviceId);
   } catch {loading.p.textContent='Unable to get a response. Check Ollama and try again.';input.value=question;}
   finally {send.disabled=device.disabled=clear.disabled=false;messages.scrollTop=messages.scrollHeight;}
 });
})();
