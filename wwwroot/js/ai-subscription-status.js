(() => {
 const panel = document.getElementById('aiSubscriptionStatus');
 if (!panel) return;
 const ar = document.documentElement.lang.startsWith('ar');
 const t = (en,arabic) => ar ? arabic : en;
 let sequence = 0;
 let expiry = null, expiryLabel = '';
 function tick() {
   if (!expiry) return;
   const minutes = Math.max(0, Math.ceil((expiry-Date.now())/60000));
   if (expiry <= Date.now()) { expiry = null; window.dispatchEvent(new CustomEvent('hm-ai-status', {detail:null})); refresh(); return; }
   const days = Math.floor(minutes/1440), hours = Math.floor(minutes%1440/60), mins=minutes%60;
   panel.querySelector('[data-expiry]').textContent = minutes ? `${expiryLabel}: ${days ? days+t('d ',' يوم ') : ''}${hours}${t('h ',' ساعة ')}${mins}${t('m remaining',' دقيقة متبقية')}` : t('Access period ended. Updating status…','انتهت مدة الوصول. جارٍ التحديث…');
 }
 setInterval(tick, 1000);
 let refreshing = false, queued = false;
 async function refresh() {
   if (refreshing) { queued = true; return; }
   refreshing = true;
   const request = ++sequence;
   try {
     const response = await fetch(panel.dataset.url, {cache:'no-store', credentials:'same-origin'});
     if (!response.ok) throw new Error('Status unavailable');
     const s = await response.json();
     if (request !== sequence) return;
     if (!Number.isFinite(s.dailyLimit) || !Number.isFinite(s.remaining)) throw new Error('Invalid status');
     panel.querySelector('[data-plan]').textContent = s.isPremium ? t('Premium Plan','الباقة المميزة') : s.trialAvailable ? t('Premium trial available','تجربة مميزة متاحة') : s.isTrial ? t('Premium (free trial)','تجربة مجانية مميزة') : t('Free Plan','الباقة المجانية');
     panel.querySelector('[data-access]').textContent = s.hasAdvancedAccess ? t('Full AI access','وصول كامل') : t('Free AI access','وصول مجاني');
     panel.querySelector('[data-ai-count]').textContent = `${s.remaining} / ${s.dailyLimit} ${t('remaining','متبقية')}`;
     const bar = panel.querySelector('progress');
     bar.max = Math.max(1,s.dailyLimit); bar.value = Math.min(bar.max,Math.max(0,s.remaining));
     const feature = document.getElementById('aiFeature');
     if (feature && feature.options) {
       const customer = !!document.getElementById('aiFeatureCards') || feature.dataset.customerAi === 'true';
       const free = ['GeneralQuestions','MaintenanceAdvice',customer ? 'AdvancedDiagnosis' : 'BasicDiagnosis'];
       for (const option of feature.options) {
         const advanced = !free.includes(option.value);
         option.dataset.baseLabel ??= option.textContent.replace(/ \(Premium\)$/, '');
         option.disabled = advanced && !s.hasAdvancedAccess;
         option.textContent = option.dataset.baseLabel + (option.disabled ? ' — Premium required' : '');
         const card = document.querySelector('[data-feature="'+option.value+'"]');
         if (card) { let lock = card.querySelector('.hm-feature-lock'); if (!lock) { lock=document.createElement('small'); lock.className='hm-feature-lock'; lock.textContent=' 🔒 Premium'; card.appendChild(lock); } lock.hidden=!option.disabled; card.setAttribute('aria-disabled',String(option.disabled)); }
       }
       if (feature.selectedOptions[0]?.disabled && !feature.disabled && !['MaintenanceAdvice','RepairOrReplace','ImageAnalysis'].includes(feature.value)) { feature.value = customer ? 'AdvancedDiagnosis' : 'BasicDiagnosis'; feature.dispatchEvent(new Event('change')); }
     }
     const photoButton = document.getElementById('aiPhotoButton');
     if (photoButton) {
       photoButton.disabled = !s.hasAdvancedAccess; if(document.getElementById('aiCameraButton'))document.getElementById('aiCameraButton').disabled = photoButton.disabled;
       document.getElementById('aiPhotoLock').hidden = !!s.hasAdvancedAccess;
       const isAr = document.documentElement.lang.startsWith('ar');
       const photoReady = document.getElementById('aiPhotoPreview')?.hidden === false;
       document.getElementById('aiPhotoHint').textContent = s.hasAdvancedAccess
         ? (photoReady ? (isAr ? 'الصورة جاهزة للتحليل.' : 'Photo ready to analyze.') : (isAr ? 'اختر صورة أو التقطها؛ يتم تحسينها تلقائياً.' : 'Choose an image or take a photo · automatic optimization'))
         : (isAr ? 'تحليل الصور يتطلب الباقة المميزة.' : 'Upgrade to Premium to analyze photos.');
     }
     const end = s.isTrial ? s.trialEndDate : s.isPremium ? s.paidUntil : null;
     const date = end ? new Date(/Z$|[+-]\d\d:\d\d$/.test(end) ? end : end+'Z') : null;
     expiry = date && !isNaN(date) ? date.getTime() : null;
     expiryLabel = s.isTrial ? t('Free full access','تجربة مجانية') : t('Subscription','الاشتراك');
     panel.querySelector('[data-expiry]').textContent = s.trialAvailable ? (Number.isFinite(s.trialDays) ? t(`${s.trialDays} days of full access start with your first message.`,`تبدأ تجربة ${s.trialDays} أيام مع أول رسالة.`) : t('Your free trial starts with your first AI message.','تبدأ التجربة المجانية مع أول رسالة ذكاء اصطناعي.')) : t('Free features remain available. Upgrade for additional features.','تبقى الميزات المجانية متاحة. يمكنك الترقية للمزيد.');
     tick();
     panel.querySelector('[data-notice]').textContent = s.remaining === 0 ? t('Daily message limit reached. Resets at midnight in Jordan.','بلغت الحد اليومي. يتجدد عند منتصف الليل بتوقيت الأردن.') : '';
     window.dispatchEvent(new CustomEvent('hm-ai-status', {detail:s}));
   } catch {
     window.dispatchEvent(new CustomEvent('hm-ai-status', {detail:null}));
     if (request !== sequence) return;
     const photoButton = document.getElementById('aiPhotoButton'); if(photoButton) {photoButton.disabled=true;if(document.getElementById('aiCameraButton'))document.getElementById('aiCameraButton').disabled=true;document.getElementById('aiPhotoHint').textContent='Image access unavailable. Try again shortly.';}
     expiry = null;
     panel.querySelector('[data-access]').textContent = '';
     panel.querySelector('[data-plan]').textContent = t('AI subscription','اشتراك الذكاء الاصطناعي');
     panel.querySelector('[data-ai-count]').textContent = t('Unable to load subscription status.','تعذر تحميل حالة الاشتراك.');
     panel.querySelector('[data-expiry]').textContent = '';
     panel.querySelector('[data-notice]').textContent = '';
     panel.querySelector('progress').removeAttribute('value');
   } finally { refreshing = false; if (queued) { queued = false; refresh(); } }
 }
 window.addEventListener('hm-ai-usage-changed', refresh);
 window.addEventListener('pageshow', refresh);
 document.addEventListener('visibilitychange', () => { if (!document.hidden) refresh(); });
 setInterval(() => { if (!document.hidden) refresh(); }, 120000);
 refresh();
})();
