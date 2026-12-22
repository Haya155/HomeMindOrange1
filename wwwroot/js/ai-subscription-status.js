(() => {
 const panel = document.getElementById('aiSubscriptionStatus');
 if (!panel) return;
 let sequence = 0;
 let expiry = null, expiryLabel = '';
 function tick() {
   if (!expiry) return;
   const minutes = Math.max(0, Math.ceil((expiry-Date.now())/60000));
   const days = Math.floor(minutes/1440), hours = Math.floor(minutes%1440/60), mins=minutes%60;
   panel.querySelector('[data-expiry]').textContent = minutes ? `${expiryLabel}: ${days ? days+'d ' : ''}${hours}h ${mins}m remaining` : 'Access period ended. Updating status…';
 }
 setInterval(tick, 1000);
 async function refresh() {
   const request = ++sequence;
   try {
     const response = await fetch(panel.dataset.url, {cache:'no-store', credentials:'same-origin'});
     if (!response.ok) throw new Error('Status unavailable');
     const s = await response.json();
     if (request !== sequence) return;
     if (!Number.isFinite(s.dailyLimit) || !Number.isFinite(s.remaining)) throw new Error('Invalid status');
     panel.querySelector('[data-plan]').textContent = s.isPremium ? 'Premium Plan' : 'Free Plan';
     panel.querySelector('[data-access]').textContent = s.hasAdvancedAccess ? 'Full AI access' : 'Basic AI access';
     panel.querySelector('[data-ai-count]').textContent = `${s.remaining} / ${s.dailyLimit} remaining`;
     const bar = panel.querySelector('progress');
     bar.max = Math.max(1,s.dailyLimit); bar.value = Math.min(bar.max,Math.max(0,s.remaining));
     const feature = document.getElementById('aiFeature');
     if (feature) {
       const free = ['GeneralQuestions','MaintenanceAdvice','BasicDiagnosis'];
       for (const option of feature.options) {
         const advanced = !free.includes(option.value);
         option.dataset.baseLabel ??= option.textContent.replace(/ \(Premium\)$/, '');
         option.disabled = advanced && !s.hasAdvancedAccess;
         option.textContent = option.dataset.baseLabel + (option.disabled ? ' — Premium required' : '');
       }
       if (feature.selectedOptions[0]?.disabled) { feature.value = 'BasicDiagnosis'; feature.dispatchEvent(new Event('change')); }
     }
     const photoButton = document.getElementById('aiPhotoButton');
     if (photoButton) {
       photoButton.disabled = !s.hasAdvancedAccess; if(document.getElementById('aiCameraButton'))document.getElementById('aiCameraButton').disabled = photoButton.disabled;
       document.getElementById('aiPhotoLock').hidden = !!s.hasAdvancedAccess;
       document.getElementById('aiPhotoHint').textContent = s.hasAdvancedAccess ? 'Choose an image or take a photo · automatic optimization' : 'Upgrade to Premium to analyze photos.';
     }
     const end = s.isTrial ? s.trialEndDate : s.isPremium ? s.paidUntil : null;
     const date = end ? new Date(/Z$|[+-]\d\d:\d\d$/.test(end) ? end : end+'Z') : null;
     expiry = date && !isNaN(date) ? date.getTime() : null;
     expiryLabel = s.isTrial ? 'Free full access' : 'Subscription';
     panel.querySelector('[data-expiry]').textContent = s.trialAvailable ? '48 hours of full access start with your first message.' : 'Basic features remain free. Upgrade for advanced features.';
     tick();
     panel.querySelector('[data-notice]').textContent = s.remaining === 0 ? 'Daily message limit reached. Your allowance resets tomorrow.' : '';
   } catch {
     if (request !== sequence) return;
     const photoButton = document.getElementById('aiPhotoButton'); if(photoButton) {photoButton.disabled=true;if(document.getElementById('aiCameraButton'))document.getElementById('aiCameraButton').disabled=true;document.getElementById('aiPhotoHint').textContent='Image access unavailable. Try again shortly.';}
     expiry = null;
     panel.querySelector('[data-access]').textContent = '';
     panel.querySelector('[data-plan]').textContent = 'AI subscription';
     panel.querySelector('[data-ai-count]').textContent = 'Unable to load subscription status.';
     panel.querySelector('[data-expiry]').textContent = '';
     panel.querySelector('[data-notice]').textContent = '';
     panel.querySelector('progress').removeAttribute('value');
   }
 }
 window.addEventListener('hm-ai-usage-changed', refresh);
 window.addEventListener('pageshow', refresh);
 document.addEventListener('visibilitychange', () => { if (!document.hidden) refresh(); });
 setInterval(() => { if (!document.hidden) refresh(); }, 30000);
 refresh();
})();
