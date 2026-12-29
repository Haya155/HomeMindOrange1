(() => {
 const panel = document.getElementById('aiSubscriptionStatus');
 if (!panel) return;
 let sequence = 0;
 let expiry = null, expiryLabel = '';
 function tick() {
   if (!expiry) return;
   const minutes = Math.max(0, Math.ceil((expiry-Date.now())/60000));
   if (expiry <= Date.now()) { expiry = null; window.dispatchEvent(new CustomEvent('hm-ai-status', {detail:null})); refresh(); return; }
   const days = Math.floor(minutes/1440), hours = Math.floor(minutes%1440/60), mins=minutes%60;
   panel.querySelector('[data-expiry]').textContent = minutes ? `${expiryLabel}: ${days ? days+'d ' : ''}${hours}h ${mins}m remaining` : 'Access period ended. Updating status…';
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
     panel.querySelector('[data-plan]').textContent = s.isPremium ? 'Premium Plan' : s.trialAvailable ? 'Premium trial available' : s.isTrial ? 'Premium (free trial)' : 'Free Plan';
     panel.querySelector('[data-access]').textContent = s.hasAdvancedAccess ? 'Full AI access' : 'Free AI access';
     panel.querySelector('[data-ai-count]').textContent = `${s.remaining} / ${s.dailyLimit} remaining`;
     const bar = panel.querySelector('progress');
     bar.max = Math.max(1,s.dailyLimit); bar.value = Math.min(bar.max,Math.max(0,s.remaining));
     const feature = document.getElementById('aiFeature');
     if (feature) {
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
     expiryLabel = s.isTrial ? 'Free full access' : 'Subscription';
     panel.querySelector('[data-expiry]').textContent = s.trialAvailable ? (Number.isFinite(s.trialDays) ? `${s.trialDays} days of full access start with your first message.` : 'Your free trial starts with your first message.') : 'Free features remain available. Upgrade for additional features.';
     tick();
     panel.querySelector('[data-notice]').textContent = s.remaining === 0 ? 'Daily message limit reached. Your allowance resets tomorrow.' : '';
     const insights = document.getElementById('companySmartInsights');
     if (insights) { insights.hidden = !s.hasAdvancedAccess; }
     window.dispatchEvent(new CustomEvent('hm-ai-status', {detail:s}));
   } catch {
     window.dispatchEvent(new CustomEvent('hm-ai-status', {detail:null}));
     if (request !== sequence) return;
     const photoButton = document.getElementById('aiPhotoButton'); if(photoButton) {photoButton.disabled=true;if(document.getElementById('aiCameraButton'))document.getElementById('aiCameraButton').disabled=true;document.getElementById('aiPhotoHint').textContent='Image access unavailable. Try again shortly.';}
     expiry = null;
     panel.querySelector('[data-access]').textContent = '';
     panel.querySelector('[data-plan]').textContent = 'AI subscription';
     panel.querySelector('[data-ai-count]').textContent = 'Unable to load subscription status.';
     panel.querySelector('[data-expiry]').textContent = '';
     panel.querySelector('[data-notice]').textContent = '';
     panel.querySelector('progress').removeAttribute('value');
   } finally { refreshing = false; if (queued) { queued = false; refresh(); } }
 }
 window.addEventListener('hm-ai-usage-changed', () => { window.dispatchEvent(new CustomEvent('hm-ai-status', {detail:null})); refresh(); });
 window.addEventListener('pageshow', refresh);
 document.addEventListener('visibilitychange', () => { if (!document.hidden) refresh(); });
 setInterval(() => { if (!document.hidden) refresh(); }, 120000);
 refresh();
})();
