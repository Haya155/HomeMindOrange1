(() => {
 const form = document.getElementById('chatForm'), input = document.getElementById('chatInput');
 const device = document.getElementById('chatDevice'), messages = document.getElementById('chatMessages');
 const send = form.querySelector('button[type="submit"]'), clear = document.getElementById('clearChat');
 const voiceButton = document.createElement('button'); voiceButton.type='button'; voiceButton.id='aiVoiceButton'; voiceButton.className='ai-voice-button'; voiceButton.setAttribute('aria-label','Speak your message'); voiceButton.title='Speak your message'; voiceButton.innerHTML='<i class="bi bi-mic-fill"></i>'; send.before(voiceButton);
 const featureSelect=document.getElementById('aiFeature');
 const requestedFeature = new URLSearchParams(location.search).get('feature');
 const requestedDeviceId = new URLSearchParams(location.search).get('deviceId');
 if (requestedFeature && [...featureSelect.options].some(o => o.value === requestedFeature)) featureSelect.value = requestedFeature;
 if (requestedDeviceId && [...device.options].some(o => o.value === requestedDeviceId)) device.value = requestedDeviceId;
 let voiceText=null;
 input.addEventListener("input",()=>{voiceText=null;});
 const SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
 let recognition = null;
 if (!SpeechRecognition) { voiceButton.disabled = true; voiceButton.title = 'Voice input is not supported in this browser'; }
 else {
   recognition = new SpeechRecognition(); recognition.lang = document.documentElement.lang || 'en-US'; recognition.interimResults = false; recognition.continuous = false;
   recognition.onstart = () => { voiceButton.classList.add('is-listening'); voiceButton.setAttribute('aria-label','Listening'); };
   recognition.onend = () => { voiceButton.classList.remove('is-listening'); voiceButton.setAttribute('aria-label','Speak your message'); };
   recognition.onerror = () => voiceButton.classList.remove('is-listening');
   recognition.onresult = e => { input.value = e.results[0][0].transcript; voiceText=input.value.trim(); input.focus(); };
   voiceButton.addEventListener('click', () => { try { recognition.start(); } catch {} });
 }
 function speak(text) { if (!('speechSynthesis' in window) || !text) return; window.speechSynthesis.cancel(); const utterance = new SpeechSynthesisUtterance(text); utterance.lang = document.documentElement.lang || 'en-US'; utterance.rate = 1; window.speechSynthesis.speak(utterance); }
 document.getElementById('aiStopVoice').addEventListener('click',()=>window.speechSynthesis?.cancel());
 const welcome = messages.innerHTML;
 let conversationId = null;
 // Render only simple bold emphasis; all model text remains inert DOM text.
 function renderAssistantText(node, text) {
   node.replaceChildren();
   const parts = String(text ?? '').split(/(\*\*[^*\n]+\*\*)/g);
   for (const part of parts) {
     if (part.startsWith('**') && part.endsWith('**') && part.length > 4) {
       const strong = document.createElement('strong'); strong.textContent = part.slice(2,-2); node.append(strong);
     } else node.append(document.createTextNode(part));
   }
   node.style.whiteSpace = 'pre-wrap';
   node.style.overflowWrap = 'anywhere';
 }
 function add(role, text) {
   const row = document.createElement('div'); row.className = 'chat-message ' + role;
   const avatar = document.createElement('div'); avatar.className = 'chat-avatar';
   avatar.innerHTML = role === 'assistant' ? '<span class="hm-chat-bot"><i></i><i></i></span>' : '<i class="bi bi-person-fill"></i>';
   const bubble = document.createElement('div'); bubble.className = 'chat-bubble';
   const name = document.createElement('strong'); name.textContent = role === 'assistant' ? 'HOMEmind AI' : 'You';
   const p = document.createElement('p'); p.textContent = text; if(role === 'assistant') renderAssistantText(p,text); p.dir='auto';
   bubble.append(name,p); row.append(avatar,bubble); messages.append(row); messages.scrollTop = messages.scrollHeight;
   return {p,bubble};
 }
 function reset() { voiceText=null; window.speechSynthesis?.cancel(); conversationId = null; messages.innerHTML = welcome; input.value = ''; }
 function busy(value) { send.disabled=device.disabled=clear.disabled=value; window.dispatchEvent(new Event('hm-ai-chat-busy-changed')); }
 function serviceLink(bubble, deviceId, label) {
   const f=document.createElement('form'); f.method='post'; f.action='/live-dispatch/prepare-summary'; f.target='_top';
   const token=form.querySelector('input[name="__RequestVerificationToken"]')?.value;
   f.innerHTML='<input type="hidden" name="deviceId" value="'+encodeURIComponent(deviceId)+'"><input type="hidden" name="conversationId" value="'+encodeURIComponent(conversationId)+'"><input type="hidden" name="__RequestVerificationToken" value="'+(token || '')+'">';
   const a=document.createElement('button'); a.type='submit'; a.className='chat-service-action'; a.textContent=label || 'Request a technician'; f.append(a); f.addEventListener('submit',()=>{a.disabled=true;a.textContent=/[\u0600-\u06ff]/.test(bubble.textContent)?'جاري إعداد الملخص…':'Preparing service summary…';}); bubble.append(f);
 }
 async function restore(deviceId) {
   busy(true); reset();
   try {
     const response=await fetch('/ai-assistant/history'+(deviceId?'?deviceId='+encodeURIComponent(deviceId):''),{cache:'no-store'});
     if(!response.ok) throw Error();
     const result=await response.json();
     if(result.conversationId){conversationId=result.conversationId;device.value=String(result.deviceId);let last;
       for(const m of result.messages) last=add(m.sender==='User'?'user':'assistant',m.content);
       if(result.offerService && last) serviceLink(last.bubble,result.deviceId, /Your warranty is active|الضمان ساري/.test(last.p.textContent) ? 'Request Authorized Service Center' : 'Request a technician');
     }
   } catch {add('assistant','Unable to restore your conversation. Reload to try again.');return;}
   finally {busy(false);}
 }
 clear.addEventListener('click',async()=>{
   if(!device.value){reset();return;} busy(true);
   try {const response=await fetch('/ai-assistant/new',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':form.querySelector('input[name="__RequestVerificationToken"]').value},body:JSON.stringify({deviceId:Number(device.value),question:'',conversationId:null})});
   if(!response.ok) throw Error(); const result=await response.json();reset();conversationId=result.conversationId;
   } catch {add('assistant','Unable to start a new chat. Try again.');} finally {busy(false);}
 });
 device.addEventListener('change',()=>{if(device.value)restore(device.value);else reset();});
 restore(device.value);
 document.querySelectorAll('#chatSuggestions button').forEach(b => b.addEventListener('click',()=>{input.value=b.textContent;input.focus();}));
 form.addEventListener('submit',async e => {
   e.preventDefault(); const question=input.value.trim(); if (!question || send.disabled) return;
   if (!device.value) { add('assistant','Please select your device first.'); return; }
   const selectedFeature=featureSelect.value;
   const spoken=voiceText!==null && voiceText===question; voiceText=null; window.speechSynthesis?.cancel(); add('user',question); input.value=''; send.disabled=device.disabled=clear.disabled=true;
   const ar=/[\u0600-\u06ff]/.test(question);
   const loading=add('assistant',ar?'جاري تحليل معلومات الجهاز والمشكلة…':'HOMEmind AI is analyzing your device and issue…');
   loading.p.setAttribute('role','status');
   try {
     const response=await fetch('/ai-assistant/ask',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':form.querySelector('input[name="__RequestVerificationToken"]').value},body:JSON.stringify({question,deviceId:Number(device.value),conversationId,feature:selectedFeature,image:null})});
     const result=await response.json(); if (!response.ok) {loading.p.textContent=result.answer || "Unable to send message."; input.value=question; return;}
     conversationId=result.conversationId; renderAssistantText(loading.p,result.answer); loading.p.dir='auto'; if(spoken)speak(result.answer); const listen=document.createElement("button");listen.type="button";listen.className="btn btn-sm ai-listen";listen.textContent="Listen";listen.addEventListener("click",()=>speak(result.answer));loading.bubble.append(listen); 
     if(result.offerService) serviceLink(loading.bubble,result.deviceId,result.serviceLabel);
   } catch {loading.p.textContent='Unable to get a response. Check Ollama and try again.';input.value=question;}
   finally {send.disabled=device.disabled=clear.disabled=false;messages.scrollTop=messages.scrollHeight;window.dispatchEvent(new Event('hm-ai-usage-changed'));}
 });
})();
