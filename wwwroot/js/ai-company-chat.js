(() => {
 const form = document.getElementById('chatForm'), input = document.getElementById('chatInput');
 const device = document.getElementById('chatDevice'), messages = document.getElementById('chatMessages');
 const send = form.querySelector('button[type="submit"]'), clear = document.getElementById('clearChat');
 const voiceButton = document.createElement('button'); voiceButton.type='button'; voiceButton.id='aiVoiceButton'; voiceButton.className='ai-voice-button'; voiceButton.setAttribute('aria-label','Speak your message'); voiceButton.title='Speak your message'; voiceButton.innerHTML='<i class="bi bi-mic-fill"></i>'; send.before(voiceButton);
 const featureSelect=document.getElementById('aiFeature'), photo=document.getElementById('aiImage'), panel=document.getElementById('aiImagePanel');
 const photoButton=document.getElementById('aiPhotoButton'), preview=document.getElementById('aiPhotoPreview'), thumb=document.getElementById('aiPhotoThumb'), hint=document.getElementById('aiPhotoHint');
 const requestedFeature = new URLSearchParams(location.search).get('feature');
 const requestedDeviceId = new URLSearchParams(location.search).get('deviceId');
 if (requestedFeature && [...featureSelect.options].some(o => o.value === requestedFeature)) featureSelect.value = requestedFeature;
 if (requestedDeviceId && [...device.options].some(o => o.value === requestedDeviceId)) device.value = requestedDeviceId;
 let previewUrl=null, preparedPhoto=null, voiceText=null, photoVersion=0;
 const camera=document.getElementById("aiCamera"), cameraButton=document.getElementById("aiCameraButton");
 let stream=null;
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
 function stopCamera(){if(stream)stream.getTracks().forEach(t=>t.stop());stream=null;camera.srcObject=null;document.getElementById('aiCameraPanel').hidden=true;}
 function clearPhoto(){photoVersion++;preparedPhoto=null;photo.value='';preview.hidden=true;thumb.removeAttribute('src');if(previewUrl)URL.revokeObjectURL(previewUrl);previewUrl=null;stopCamera();}
 async function preparePhoto(file){
   clearPhoto(); const version=photoVersion;
   if(!file)return;
   try {
     if(file.size>40*1024*1024)throw Error('Choose an image smaller than 40 MB.');
     const bitmap=await createImageBitmap(file);
     const canvas=document.createElement('canvas');const scale=Math.min(1,1600/Math.max(bitmap.width,bitmap.height));
     canvas.width=Math.max(1,Math.round(bitmap.width*scale));canvas.height=Math.max(1,Math.round(bitmap.height*scale));
     const ctx=canvas.getContext('2d');ctx.fillStyle='#fff';ctx.fillRect(0,0,canvas.width,canvas.height);ctx.drawImage(bitmap,0,0,canvas.width,canvas.height);bitmap.close();
     const blob=await new Promise(resolve=>canvas.toBlob(resolve,'image/jpeg',0.85));
     if(!blob||blob.size>4*1024*1024)throw Error('Unable to optimize this image.');
     if(version!==photoVersion)return;
     preparedPhoto=blob;previewUrl=URL.createObjectURL(blob);thumb.src=previewUrl;document.getElementById('aiPhotoName').textContent=file.name||'Camera photo';preview.hidden=false;hint.textContent='Photo ready to analyze.';
   } catch(e){if(version===photoVersion)hint.textContent='Unable to read this image. Convert it to JPG or PNG and try again.';}
 }
 featureSelect.addEventListener('change',()=>{panel.hidden=featureSelect.value!=='ImageAnalysis';if(panel.hidden)clearPhoto();});
 photoButton.addEventListener('click',()=>{if(!send.disabled)photo.click();});
 photo.addEventListener('change',()=>{preparePhoto(photo.files[0]);});
 document.getElementById('aiPhotoRemove').addEventListener('click',clearPhoto);
 cameraButton.addEventListener('click',async()=>{if(photoButton.disabled||send.disabled)return;clearPhoto();const version=photoVersion;try{const next=await navigator.mediaDevices.getUserMedia({video:{facingMode:{ideal:'environment'}},audio:false});if(version!==photoVersion){next.getTracks().forEach(t=>t.stop());return;}stream=next;camera.srcObject=stream;document.getElementById('aiCameraPanel').hidden=false;}catch{hint.textContent='Camera unavailable. Check browser permissions or upload a photo.';}});
 document.getElementById('aiCameraCancel').addEventListener('click',stopCamera);
 document.getElementById('aiCameraCapture').addEventListener('click',()=>{if(!camera.videoWidth)return;const canvas=document.createElement('canvas');canvas.width=camera.videoWidth;canvas.height=camera.videoHeight;canvas.getContext('2d').drawImage(camera,0,0);stopCamera();canvas.toBlob(blob=>{if(blob)preparePhoto(new File([blob],'Camera photo.jpg',{type:'image/jpeg'}));},'image/jpeg',0.9);});
 window.addEventListener('pagehide',stopCamera);
 document.getElementById('aiStopVoice').addEventListener('click',()=>window.speechSynthesis?.cancel());
 function readPhoto(file){return new Promise((resolve,reject)=>{const reader=new FileReader();reader.onload=()=>resolve(String(reader.result).split(',')[1]);reader.onerror=reject;reader.readAsDataURL(file);});}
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
 function reset() { voiceText=null; window.speechSynthesis?.cancel(); conversationId = null; messages.innerHTML = welcome; input.value = ''; clearPhoto(); featureSelect.dispatchEvent(new Event('change')); }
 function busy(value) { send.disabled=device.disabled=clear.disabled=value; }
 function serviceLink(bubble, deviceId, label) {
   const a=document.createElement('a');a.className='chat-service-action';a.textContent=label || 'Request a technician';a.href='/company-live-dispatch?deviceId='+deviceId+'&conversationId='+conversationId;a.target='_top';bubble.append(a);
 }
 async function restore(deviceId) {
   busy(true); reset();
   try {
     const response=await fetch('/company-ai-assistant/history'+(deviceId?'?deviceId='+encodeURIComponent(deviceId):''),{cache:'no-store'});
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
   try {const response=await fetch('/company-ai-assistant/new',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':form.querySelector('input[name="__RequestVerificationToken"]').value},body:JSON.stringify({deviceId:Number(device.value),question:'',conversationId:null})});
   if(!response.ok) throw Error(); const result=await response.json();reset();conversationId=result.conversationId;
   } catch {add('assistant','Unable to start a new chat. Try again.');} finally {busy(false);}
 });
 device.addEventListener('change',()=>{if(device.value)restore(device.value);else reset();});
 (async()=>{ await restore(device.value); if (requestedFeature) { device.value=requestedDeviceId || device.value; featureSelect.value=requestedFeature; input.value='Analyze this device using its recorded warranty, maintenance, and repair history. Explain what needs attention and the next safe action. Do not assume missing information.'; form.requestSubmit(); } })();
 document.querySelectorAll('#chatSuggestions button').forEach(b => b.addEventListener('click',()=>{input.value=b.textContent;input.focus();}));
 form.addEventListener('submit',async e => {
   e.preventDefault(); const question=input.value.trim() || (preparedPhoto ? 'Analyze the visible problem in this photo.' : ''); if (!question || send.disabled) return;
   if (!device.value) { add('assistant','Please select your device first.'); return; }
   const selectedFeature=featureSelect.value, file=preparedPhoto;
   if(selectedFeature==='ImageAnalysis' && !file){add('assistant','Upload or take a photo first.');return;}
   const spoken=voiceText!==null && voiceText===question; voiceText=null; window.speechSynthesis?.cancel(); add('user',question); input.value=''; send.disabled=device.disabled=clear.disabled=true;
   const loading=add('assistant','HOMEmind AI is thinking...');
   try {
     const response=await fetch('/company-ai-assistant/ask',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':form.querySelector('input[name="__RequestVerificationToken"]').value},body:JSON.stringify({question,deviceId:Number(device.value),conversationId,feature:selectedFeature,image:selectedFeature==='ImageAnalysis'?await readPhoto(file):null})});
     const result=await response.json(); if (!response.ok) {loading.p.textContent=result.answer || "Unable to send message."; input.value=question; return;}
     conversationId=result.conversationId; loading.p.textContent=result.answer; if(spoken)speak(result.answer); const listen=document.createElement("button");listen.type="button";listen.className="btn btn-sm ai-listen";listen.textContent="Listen";listen.addEventListener("click",()=>speak(result.answer));loading.bubble.append(listen); clearPhoto(); 
     if(result.offerService) serviceLink(loading.bubble,result.deviceId,result.serviceLabel);
   } catch {loading.p.textContent='Unable to get a response. Check Ollama and try again.';input.value=question;}
   finally {send.disabled=device.disabled=clear.disabled=false;messages.scrollTop=messages.scrollHeight;window.dispatchEvent(new Event('hm-ai-usage-changed'));}
 });
})();
