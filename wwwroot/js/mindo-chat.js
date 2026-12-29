(() => {
 let ar=document.documentElement.lang.startsWith('ar'); const t=(en,arabic)=>ar?arabic:en;
 try {document.documentElement.dataset.hmTheme=parent.document.documentElement.dataset.hmTheme||'light';}catch{}
 const messages=document.getElementById('messages'), input=document.getElementById('question'), choices=document.getElementById('choices'), actions=document.getElementById('actions');
 let selectedId=null; let step='', draft={}, data=null, busy=false, history=[], image=null, voice=false;
 const token=()=>document.querySelector('[name=__RequestVerificationToken]').value;
 async function ask(q){const waiting=bubble(t('Preparing your answer…','جارٍ إعداد الإجابة…'));waiting.setAttribute('role','status');const send=document.getElementById('send');send.disabled=true;try{const r=await fetch('/mindo/ask',{method:'POST',headers:{'Content-Type':'application/json','RequestVerificationToken':token()},body:JSON.stringify({question:q,history,image})});if(!r.ok){window.dispatchEvent(new Event('hm-ai-usage-changed'));bubble(r.status===403?t('Premium required.','تحتاج اشتراكاً مميزاً.'):r.status===429?t('Daily limit reached.','بلغت الحد اليومي.'):t('AI unavailable. Check Ollama.','تعذر الاتصال بالذكاء الاصطناعي.'));return;}const a=(await r.json()).answer;bubble(a);window.dispatchEvent(new Event('hm-ai-usage-changed'));history.push({role:'user',content:q},{role:'assistant',content:a});history=history.slice(-8);if(voice&&window.speechSynthesis){const u=new SpeechSynthesisUtterance(a);u.lang=ar?'ar-JO':'en-US';speechSynthesis.cancel();speechSynthesis.speak(u);}}finally{waiting.remove();send.disabled=false;}}
 // Diagnosis lives in the existing Mindo transcript and uses the original diagnostic workflow.
 let diagnosis = null, pendingFault = null;
 const diagnosisContext=document.getElementById('diagnosisContext'), diagnosisName=document.getElementById('diagnosisDeviceName'), endDiagnosis=document.getElementById('endDiagnosis');
 function showDiagnosisDevice(d){diagnosisName.textContent=d.name;const badge=document.getElementById('diagnosisWarranty');badge.dataset.state=HmDevicePicker.warranty(d.warrantyEndDate,data.today);badge.textContent=HmDevicePicker.label(badge.dataset.state);}
 function diagnosisControls(active) {
   diagnosisContext.hidden=!active;
   endDiagnosis.disabled=busy;
   document.getElementById('scan').disabled=active; // Photo upload stays for receipt/label reading, not fault diagnosis.
 }
 function exitDiagnosis(announce=true){
   diagnosis=null;pendingFault=null;step='';choices.replaceChildren();diagnosisControls(false);
   if(announce)bubble(t('Diagnosis ended. How else can I help?','تم إنهاء التشخيص. كيف يمكنني مساعدتك أيضاً؟'));
 }
 function serviceAction(target,result) {
   const form=document.createElement('form');form.method='post';form.action='/live-dispatch/prepare-summary';form.target='_top';form.className='mindo-service';
   for(const [name,value] of [['deviceId',result.deviceId],['conversationId',result.conversationId],['__RequestVerificationToken',token()]]){
     const field=document.createElement('input');field.type='hidden';field.name=name;field.value=String(value);form.append(field);
   }
   const b=document.createElement('button');b.type='submit';b.textContent=result.serviceLabel||t('Request service','طلب صيانة');
   form.append(b);form.addEventListener('submit',()=>{b.disabled=true;b.textContent=t('Preparing service summary…','جارٍ إعداد ملخص الصيانة…');});target.append(form);
 }
 async function sendDiagnosis(q) {
   const send=document.getElementById('send'),current=diagnosis;
   if(!current)return;
   const waiting=bubble(t('Analyzing your device…','جارٍ تشخيص جهازك…'));waiting.setAttribute('role','status');
   send.disabled=true;endDiagnosis.disabled=true;
   try{
     const r=await fetch('/ai-assistant/ask',{method:'POST',credentials:'same-origin',headers:{'Content-Type':'application/json','RequestVerificationToken':token()},body:JSON.stringify({question:q,deviceId:current.id,conversationId:current.conversationId,feature:'AdvancedDiagnosis',image:null})});
     const result=await r.json().catch(()=>({}));
     if(!r.ok||!result.answer){
       waiting.textContent=result.answer||t('Unable to complete diagnosis. Try again.','تعذر التشخيص. حاول مجدداً.');return;
     }
     current.conversationId=result.conversationId;
     // Only the diagnosis turns are saved for the technical summary; account chat stays private.
     waiting.textContent=result.answer.replace(/\*\*/g,'');waiting.removeAttribute('role');
     if(result.offerService)serviceAction(waiting,result);
     say(result.answer);
   }catch{waiting.textContent=t('Unable to reach the AI. Check Ollama and try again.','تعذر الاتصال بالذكاء الاصطناعي. حاول مجدداً.');}
   finally{send.disabled=false;endDiagnosis.disabled=false;messages.scrollTop=messages.scrollHeight;window.dispatchEvent(new Event('hm-ai-usage-changed'));}
 }
 async function chooseDiagnosis(q=null) {
   if(!data)await load();
   if(!data.devices.length){bubble(t('Add a device to your account first.','أضف جهازاً إلى حسابك أولاً.'));return;}
   pendingFault=q;step='diagnosis-device';choices.replaceChildren();
   bubble(t('Which device would you like to diagnose?','أي جهاز تريد تشخيصه؟'));
   const picker=document.createElement('div');picker.className='hm-device-picker';const select=document.createElement('select');select.setAttribute('aria-label',t('Select device','اختر الجهاز'));
   const placeholder=document.createElement('option');placeholder.value='';placeholder.textContent=t('Choose device','اختر الجهاز');select.append(placeholder);
   for(const d of [...data.devices].sort((a,b)=>a.name.localeCompare(b.name))){const option=document.createElement('option');option.value=String(d.deviceId);option.dataset.name=d.name;option.dataset.warranty=HmDevicePicker.warranty(d.warrantyEndDate,data.today);option.textContent=d.name+' — '+HmDevicePicker.label(option.dataset.warranty);select.append(option);}
   picker.append(select);choices.append(picker);HmDevicePicker.enhance(select);
   const start=button(choices,t('Start diagnosis','ابدأ التشخيص'),async()=>{
     if(busy||!select.value)return;
     const d=data.devices.find(x=>String(x.deviceId)===select.value);if(!d)return;
     busy=true;
     try{
       const fault=pendingFault;pendingFault=null;step='';choices.replaceChildren();
       diagnosis={id:d.deviceId,conversationId:null};selectedId=d.deviceId;
       showDiagnosisDevice(d);
       bubble(d.name,true);diagnosisControls(true);
       if(fault)await sendDiagnosis(fault);else bubble(t('Tell me what is wrong with this device.','احكيلي شو المشكلة بالجهاز.'));
     }finally{busy=false;endDiagnosis.disabled=false;}
   });
   start.classList.add('hm-device-start');start.disabled=!select.value;select.addEventListener('change',()=>{start.disabled=!select.value;});
   button(choices,t('Cancel','إلغاء'),()=>exitDiagnosis(false));
 }
 endDiagnosis.addEventListener('click',()=>{if(!busy)exitDiagnosis();});
 const faultIntent=q=>/\b(diagnos(?:e|is)|not working|won.t (?:start|turn|spin|drain|heat|cool)|black screen|leak(?:ing)?|broken|error code|stopped working|not (?:draining|spinning|heating|cooling|drying))\b|تشخيص|تحليل العطل|عطلان|خربان|خربت|عطل |ما بتشتغل|ما بشتغل|مش شغال|مش شغالة|ما عم .*تشتغل|بتسرب|بسرب|شاشة سودا|ما بتعصر|ما بتنشف|ما بتبرد/i.test(q);
 function bubble(text,mine=false){const e=document.createElement('div');e.className='bubble'+(mine?' mine':'');e.textContent=text;e.dir='auto';messages.append(e);messages.scrollTop=messages.scrollHeight;return e;}
 function button(parent,label,fn){const b=document.createElement('button');b.type='button';b.textContent=label;b.onclick=fn;parent.append(b);return b;}
 async function load(){const r=await fetch('/mindo/data',{cache:'no-store'});if(!r.ok)throw Error();data=await r.json();}
 function options(items,key,next){choices.replaceChildren();items.forEach(item=>button(choices,item.name,()=>{draft[key]=item.id;bubble(item.name,true);choices.replaceChildren();next();}));}
 let attachments={};
 function attachmentStep(){step='attachments';attachments={};choices.replaceChildren();bubble(t('Optional: attach a device photo and proof of purchase.','اختياري: أرفق صورة الجهاز وإثبات الشراء.'));
 for(const [key,label,accept] of [['DeviceImage',t('Device photo','صورة الجهاز'),'.jpg,.jpeg,.png,.webp'],['PurchaseProof',t('Proof of purchase','إثبات الشراء'),'.jpg,.jpeg,.png,.webp,.pdf']]){
 const wrap=document.createElement('div'), lab=document.createElement('label'), file=document.createElement('input'), preview=document.createElement('div');lab.textContent=label;file.type='file';file.accept=accept;file.style.maxWidth='100%';wrap.style.width='100%';lab.append(file);wrap.append(lab,preview);choices.append(wrap);file.onchange=()=>{delete attachments[key];preview.replaceChildren();const f=file.files[0];if(!f)return;if(f.size>5*1024*1024||!accept.split(',').some(ext=>f.name.toLowerCase().endsWith(ext))){file.value='';preview.textContent=t('Unsupported file or larger than 5 MB.','ملف غير مدعوم أو أكبر من 5 ميغابايت.');return;}attachments[key]=f;preview.textContent=f.name;if(f.type.startsWith('image/')){const img=document.createElement('img');img.style.maxWidth='100px';const url=URL.createObjectURL(f);img.onload=img.onerror=()=>URL.revokeObjectURL(url);img.src=url;preview.append(img);}button(preview,t('Remove','إزالة'),()=>{delete attachments[key];file.value='';preview.replaceChildren();});};}
 button(choices,t('Continue / Skip','متابعة / تخطي'),()=>{choices.replaceChildren();confirm();});}
 function confirm(){step='confirm';bubble(t('Add this device?','هل تريد إضافة هذا الجهاز؟')+'\n'+draft.name+' · '+draft.location+'\n'+[draft.modelNumber,draft.serialNumber,draft.purchaseDate,draft.purchasePrice,draft.warrantyEndDate].filter(x=>x!=null).join(' · '));button(choices,t('Confirm','تأكيد'),async()=>{if(busy)return;busy=true;try{const r=await fetch('/add-device',{method:'POST',headers:{'X-Mindo':'1','RequestVerificationToken':token()},body:(()=>{const f=new FormData();for(const [k,v] of Object.entries({...draft,...attachments}))if(v!=null)f.append(k,v);return f;})()});if(!r.ok)throw Error();bubble(t('Device added successfully.','تمت إضافة الجهاز.'));step='';choices.replaceChildren();await load();}catch{bubble(t('Could not add device. Check dates and attachments, then try again.','تعذر إضافة الجهاز. حاول مرة أخرى.'));}finally{busy=false;}});button(choices,t('Cancel','إلغاء'),()=>{step='';choices.replaceChildren();});}
 function say(text){if(voice&&window.speechSynthesis){const u=new SpeechSynthesisUtterance(text);u.lang=ar?'ar-JO':'en-US';speechSynthesis.cancel();speechSynthesis.speak(u);}}
 const date=v=>v?new Intl.DateTimeFormat(ar?'ar-JO':'en-GB',{dateStyle:'medium'}).format(new Date(v.slice(0,10)+'T12:00:00')):t('Not recorded','غير مسجل');
 const money=v=>v==null?t('Not recorded','غير مسجل'):Number(v).toFixed(2)+' '+t('JOD','د.أ');
 const status=v=>({Completed:t('Completed','مكتمل'),Paid:t('Paid','مدفوعة'),Pending:t('Pending','قيد الانتظار'),Assigned:t('Assigned','تم التعيين'),InProgress:t('In progress','قيد التنفيذ'),WaitingApproval:t('Waiting approval','بانتظار الموافقة'),PendingApproval:t('Pending approval','بانتظار الموافقة'),Rejected:t('Rejected','مرفوض'),Cancelled:t('Cancelled','ملغى'),Unpaid:t('Unpaid','غير مدفوعة')})[v]||t(v||'Unknown','غير محدد');
 function card(title,rows,url,label,kind=''){const e=document.createElement('article');e.className='record '+kind;const h=document.createElement('strong');h.textContent=title;e.append(h);for(const [k,v] of rows){const r=document.createElement('div');r.className='record-row';const l=document.createElement('span');l.textContent=k;const val=document.createElement('b');val.textContent=v;r.append(l,val);e.append(r);}if(url){const a=document.createElement('a');a.href=url;a.target='_top';a.textContent=label;e.append(a);}messages.append(e);messages.scrollTop=messages.scrollHeight;}
 function showRecords(q){const norm=x=>String(x||'').toLowerCase().replace(/[أإآ]/g,'ا').replace(/ة/g,'ه').replace(/[\u064b-\u065f]/g,'');const n=norm(q);const ds=data.devices;const groups=[[/tv|television|تلفزيون|شاشه/,/tv|television|تلفزيون|شاشه/],[/washing machine|washer|غسال/,/washing machine|washer|غسال/],[/dryer|نشاف|مجفف/,/dryer|نشاف|مجفف/],[/heater|سخان/,/heater|سخان/],[/fridge|refrigerator|ثلاج/,/fridge|refrigerator|ثلاج/]];let matches=ds.filter(d=>norm(d.name).length>2&&n.includes(norm(d.name)));if(!matches.length)for(const [a,b] of groups)if(a.test(n))matches.push(...ds.filter(d=>b.test(norm(d.name))));matches=[...new Set(matches)];const warranty=/warranty|كفال|ضمان/.test(n),invoice=/invoice|فاتور|فواتير|دفعت|repair cost/.test(n),tracking=/track|status|request|وين وصل|طلب|حاله الصيانه/.test(n),maintenance=/maintenance|بحاجه لصيانه|بده صيانه|بدها صيانه|موعد الصيانه/.test(n),details=/details|information|tell me about|معلومات|احكيلي عن|تفاصيل/.test(n),list=/my devices|all devices|اجهز|الاجهزه/.test(n);if(!warranty&&!invoice&&!tracking&&!maintenance&&!details&&!list)return false;
 if(matches.length>1&&!list){bubble(t('Which device do you mean?','أي جهاز تقصد؟'));choices.replaceChildren();matches.forEach(d=>{const b=button(choices,d.name,()=>{selectedId=d.deviceId;choices.replaceChildren();reply(q+' '+d.name);});const badge=document.createElement('span');badge.className='hm-device-state';badge.dataset.state=HmDevicePicker.warranty(d.warrantyEndDate,data.today);badge.textContent=HmDevicePicker.label(badge.dataset.state);b.classList.add('hm-device-match');b.append(badge);});return true;}
 if(matches.length===1)selectedId=matches[0].deviceId;const follow=/its|it\b|كفالتها|كفالته|صيانتها|صيانته/.test(n);if(!matches.length&&follow&&selectedId)matches=ds.filter(d=>d.deviceId===selectedId);const explicit=groups.some(([a])=>a.test(n));if(!matches.length&&explicit){bubble(t('I could not find that device in your account.','لم أجد هذا الجهاز في حسابك.'));return true;}let devices=matches.length?matches:ds;if(warranty&&/expired|منتهي|منتهيه/.test(n))devices=devices.filter(d=>d.warrantyEndDate&&d.warrantyEndDate.slice(0,10)<data.today);else if(warranty&&/active warranty|under warranty|ضمن الكفال|ساري/.test(n))devices=devices.filter(d=>d.warrantyEndDate&&d.warrantyEndDate.slice(0,10)>=data.today);const ids=new Set(devices.map(d=>d.deviceId));const requests=data.requests.filter(r=>!matches.length||ids.has(r.deviceId));let intro='';
 if(invoice||tracking){let rows=invoice?requests.filter(r=>r.total!=null):requests;if(invoice&&/unpaid|not paid|غير مدفوع|مش مدفوع/.test(n))rows=rows.filter(r=>r.payment!=='Paid');else if(invoice&&/\bpaid\b|مدفوعه|مدفوع/.test(n))rows=rows.filter(r=>r.payment==='Paid');if(/latest|last|اخر/.test(n))rows=rows.slice(0,1);intro=rows.length?t('Matching records among your latest 10 requests.','السجلات المطابقة ضمن أحدث 10 طلبات.'):t('No matching records among your latest 10 requests. Open Service History for all records.','لا توجد سجلات مطابقة ضمن أحدث 10 طلبات. افتح سجل الصيانة لجميع السجلات.');bubble(intro);rows.forEach(r=>card(r.device,[[t('Date','التاريخ'),date(r.createdAt)],[t('Request','الطلب'),r.problemTitle||'—'],[t('Status','الحالة'),status(invoice?r.payment:r.requestStatus)],...(invoice?[[t('Amount','المبلغ'),money(r.total)]]:[])],'/services-history/'+(invoice?'invoice/':'tracking/')+r.serviceRequestId,t('View details','عرض التفاصيل')));}
 else if(maintenance){const today=new Date(data.today+'T00:00:00');const due=[];let unknown=0;for(const d of devices){const months=({'Every month':1,'Every 3 months':3,'Every 6 months':6,'Every year':12,'No schedule':0})[d.maintenanceInterval]??12;if(!months)continue;const base=[d.lastServiceDate,d.lastCompleted].filter(Boolean).sort().pop()||d.purchaseDate;if(!base){unknown++;continue;}const x=new Date(base.slice(0,10)+'T00:00:00');const day=x.getDate();x.setDate(1);x.setMonth(x.getMonth()+months);x.setDate(Math.min(day,new Date(x.getFullYear(),x.getMonth()+1,0).getDate()));const lead=({'1 week':7,'2 weeks':14,'1 month':30})[d.reminderLead]||0;const days=Math.round((x-today)/86400000);if(days<=lead)due.push([d,x,days]);}intro=due.length?t('Devices needing maintenance:','الأجهزة التي تحتاج صيانة:'):t('No scheduled maintenance reminders are due.','لا توجد تذكيرات صيانة مستحقة حسب الجدول.');bubble(intro);due.forEach(([d,x,days])=>card(d.name,[[t('Scheduled date','الموعد'),x.toLocaleDateString(ar?'ar-JO':'en-GB')],[t('Status','الحالة'),days<0?t('Overdue','متأخرة'):days===0?t('Due today','مستحقة اليوم'):t('Upcoming','قريبة')]],'/device-details/'+d.deviceId,t('View device','عرض الجهاز')));if(unknown)bubble(t('Some devices have no service or purchase date.','بعض الأجهزة ليس لها تاريخ شراء أو صيانة مسجل.'));}
 else {intro=t('Devices found: ','عدد الأجهزة: ')+devices.length;bubble(intro);devices.forEach(d=>{const rows=[[t('Brand','الشركة'),d.brand||'—']];if(warranty||details){rows.push([t('Warranty expiry','انتهاء الكفالة'),date(d.warrantyEndDate)]);if(d.warrantyEndDate){const end=d.warrantyEndDate.slice(0,10),today=data.today;rows.push([t('Warranty status','حالة الكفالة'),end<today?t('Expired','منتهية'):end===today?t('Ends today','تنتهي اليوم'):t('Active','سارية')]);}}if(details)rows.push([t('Model','الموديل'),d.modelNumber||'—'],[t('Location','الموقع'),d.location||'—'],[t('Purchase date','تاريخ الشراء'),date(d.purchaseDate)],[t('Price','السعر'),money(d.purchasePrice)]);card(d.name,rows,'/device-details/'+d.deviceId,t('View device','عرض الجهاز'));});}say(intro);return true;}
 function accountQuestion(q){const n=q.toLowerCase().replace(/[أإآ]/g,"ا").replace(/ى/g,"ي").replace(/ة/g,"ه").replace(/[\u064b-\u065f\u0670\u0640]/g,"");const plan=/subscription|اشتراك|باقه|my plan|current plan|quota/.test(n);const quota=/رساله|رسائل|messages?|رصيد/.test(n)&&/كم|ضايل|ضال|متبقي|باقي|remaining|how many|limit|حد|رصيد/.test(n);const payment=/\b(paid|spent|spend|payments?)\b|دفعت|دفعنا|مدفوع|صرفت/.test(n)||/cost|تكاليف|تكلفه|مصاريف|مصروف/.test(n)&&/maintenance|repair|صيانه|تصليح/.test(n);return plan||quota||payment&&!/unpaid|not paid|غير مدفوع|مش مدفوع|مستحقات|فاتور|invoice|how to|كيف ادفع|estimate|quote|عرض سعر|كم رح|will cost/.test(n);}
 async function reply(q){if(busy)return;busy=true;const arabic=(q.match(/[\u0621-\u064a]/g)||[]).length, latin=(q.match(/[a-z]/gi)||[]).length;if(arabic!==latin)ar=arabic>latin;bubble(q,true);try{
 if(diagnosis){
   if(/^(end diagnosis|cancel diagnosis|إنهاء التشخيص|انهاء التشخيص|إلغاء التشخيص)$/i.test(q)){exitDiagnosis();return;}
   await sendDiagnosis(q);return;
 }
 if(!step&&!image&&faultIntent(q)){await chooseDiagnosis(/^(device diagnosis|diagnose device|تشخيص الأجهزة|تشخيص الجهاز|تحليل العطل)$/i.test(q)?null:q);return;}
 if(!step&&!image&&accountQuestion(q)){await ask(q);return;}await load();if(step && /^(cancel|إلغاء|الغاء|الغِ|الغي)$/i.test(q)){step='';draft={};choices.replaceChildren();bubble(t('Cancelled.','تم الإلغاء.'));return;}if(step==='name'){draft.name=q;step='category';bubble(t('Choose its category.','اختر نوع الجهاز.'));options(data.categories,'categoryId',()=>{step='brand';bubble(t('Choose its brand.','اختر الشركة المصنعة.'));options(data.brands,'manufacturerId',()=>{step='location';bubble(t('Which room is it in?','في أي غرفة؟'));});});return;}if(step==='location'){draft.location=q;step='model';bubble(t('Model number? Type skip if unknown.','ما رقم الموديل؟ اكتب تخطي إذا لم تعرف.'));return;}if(step==='model'){draft.modelNumber=/^(skip|تخطي)$/i.test(q)?null:q;step='serial';bubble(t('Serial number? Type skip if unknown.','الرقم التسلسلي؟ أو تخطي.'));return;}if(step==='serial'){draft.serialNumber=/^(skip|تخطي)$/i.test(q)?null:q;step='purchase';bubble(t('Purchase date (YYYY-MM-DD) or skip?','تاريخ الشراء YYYY-MM-DD أو تخطي؟'));return;}if(step==='purchase'||step==='warranty'){const skip=/^(skip|تخطي)$/i.test(q);if(!skip&&(!/^\d{4}-\d{2}-\d{2}$/.test(q)||!Number.isFinite(Date.parse(q))||new Date(q).toISOString().slice(0,10)!==q)){bubble(t('Enter a valid date or skip.','أدخل تاريخاً صحيحاً أو تخطي.'));return;}draft[step==='purchase'?'purchaseDate':'warrantyEndDate']=skip?null:q;if(step==='purchase'){step='price';bubble(t('Purchase price in JOD or skip?','سعر الشراء بالدينار أو تخطي؟'));}else attachmentStep();return;}if(step==='price'){const skip=/^(skip|تخطي)$/i.test(q);if(!skip&&(!Number.isFinite(Number(q))||Number(q)<0)){bubble(t('Enter a valid price.','أدخل سعراً صحيحاً.'));return;}draft.purchasePrice=skip?null:Number(q);step='warranty';bubble(t('Warranty expiry (YYYY-MM-DD) or skip?','انتهاء الكفالة YYYY-MM-DD أو تخطي؟'));return;}if(step){bubble(t('Please choose an option below.','اختر من الخيارات أدناه.'));return;}
 if(!image && /^(add a device|إضافة جهاز|بدي أضيف|بدي اضيف|أضف جهاز|add a new)/i.test(q)){draft={};attachments={};step='name';bubble(t('What is the device name?','ما اسم الجهاز؟'));}
 else if(!image && /\bHM\s*-\s*\d+|رقم\s*الطلب|request\s*(number|#)/i.test(q)){await ask(q);}
 else if(!image && showRecords(q)){} 
 else {await ask(q);}}

 catch{bubble(t('Unable to load your data. Try again.','تعذر تحميل البيانات. حاول مرة أخرى.'));}finally{busy=false;image=null;voice=false;}}
 bubble(t('Hi! I’m Mindo. How can I help you manage your home?','مرحباً! أنا ميندو. كيف أساعدك بإدارة منزلك؟'));input.placeholder=t('Write a message…','اكتب رسالة…');document.getElementById('send').textContent=t('Send','إرسال');[t('Add a device','إضافة جهاز'),t('My devices','أجهزتي'),t('Warranty','الكفالة'),t('Track repair','تتبع الصيانة'),t('My invoices','فواتيري'),t('Total paid for maintenance','إجمالي مدفوعات الصيانة'),t('Subscription','اشتراك الذكاء الاصطناعي')].forEach(q=>button(actions,q,()=>{if(busy)return;if(diagnosis||step==="diagnosis-device"){exitDiagnosis(false);}reply(q);}));
 const diagnosisButton=document.createElement('button');diagnosisButton.type='button';diagnosisButton.dataset.primary='true';diagnosisButton.textContent=t('Device diagnosis','تشخيص الجهاز');
 diagnosisButton.onclick=async()=>{if(busy)return;if(diagnosis||step==="diagnosis-device"){exitDiagnosis(false);}busy=true;try{await load();await chooseDiagnosis();}catch{bubble(t('Unable to load your devices.','تعذر تحميل الأجهزة.'));}finally{busy=false;}};actions.prepend(diagnosisButton);
 document.getElementById('mindoForm').onsubmit=e=>{e.preventDefault();const q=input.value.trim();if(!busy&&q){input.value='';reply(q);}};
 const file=document.getElementById('scan');file.onchange=async()=>{if(busy||diagnosis||!file.files[0])return;try{const bitmap=await createImageBitmap(file.files[0]);const canvas=document.createElement('canvas');const scale=Math.min(1,1600/Math.max(bitmap.width,bitmap.height));canvas.width=Math.round(bitmap.width*scale);canvas.height=Math.round(bitmap.height*scale);canvas.getContext('2d').drawImage(bitmap,0,0,canvas.width,canvas.height);bitmap.close();image=canvas.toDataURL('image/jpeg',0.8).split(',')[1];busy=true;await ask(t('Read this appliance label or purchase receipt.','اقرأ بيانات ملصق الجهاز أو فاتورة الشراء.'));}catch{bubble(t('Unable to read image.','تعذر قراءة الصورة.'));}finally{busy=false;image=null;file.value='';}};
 const initial=new URLSearchParams(location.search);
 if(initial.get('diagnose')==='1'){
   (async()=>{if(busy)return;busy=true;try{
     await load();const d=data.devices.find(x=>String(x.deviceId)===initial.get('deviceId'));
     if(d){diagnosis={id:d.deviceId,conversationId:null};selectedId=d.deviceId;showDiagnosisDevice(d);diagnosisControls(true);bubble(t('Tell me what is wrong with this device.','احكيلي شو المشكلة بالجهاز.'));}
     else await chooseDiagnosis();
   }catch{bubble(t('Unable to load your devices.','تعذر تحميل الأجهزة.'));}finally{busy=false;endDiagnosis.disabled=false;}})();
 }
 const mic=document.getElementById('voice');mic.onclick=()=>{const R=window.SpeechRecognition||window.webkitSpeechRecognition;if(!R){bubble(t('Voice input unavailable.','الإدخال الصوتي غير متاح.'));return;}const r=new R();r.lang=ar?'ar-JO':'en-US';r.onresult=e=>{voice=true;reply(e.results[0][0].transcript);};r.onerror=()=>bubble(t('Microphone unavailable.','الميكروفون غير متاح.'));r.start();};

})();