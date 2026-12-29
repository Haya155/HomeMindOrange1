// Photo tool belongs to the report page only. The diagnosis chat has no image controls.
(() => {
  const byId = id => document.getElementById(id);
  const feature = byId('aiFeature'), device = byId('chatDevice'), input = byId('aiImage');
  if (!input || !feature || !device) return;
  const panel = byId('aiImagePanel'), chart = byId('aiConsultationPanel');
  const preview = byId('aiPhotoPreview'), thumb = byId('aiPhotoThumb'), hint = byId('aiPhotoHint');
  const photoButton = byId('aiPhotoButton'), cameraButton = byId('aiCameraButton'), camera = byId('aiCamera');
  const ar = document.documentElement.lang.startsWith('ar');
  const t = (en, arabic) => ar ? arabic : en;
  const busy = () => chart.getAttribute('aria-busy') === 'true';
  let previewUrl = null, photoVersion = 0, stream = null;
  function emit(blob) { window.dispatchEvent(new CustomEvent('hm-ai-analysis-photo', { detail: {blob} })); }
  function stopCamera() {
    if (stream) stream.getTracks().forEach(track => track.stop());
    stream = null; camera.srcObject = null; byId('aiCameraPanel').hidden = true;
  }
  function clearPhoto() {
    photoVersion++; input.value = ''; preview.hidden = true; thumb.removeAttribute('src');
    byId('aiPhotoEmpty').hidden = false; byId('aiPhotoButtonLabel').textContent=t('Upload a photo','رفع صورة');
    if (previewUrl) URL.revokeObjectURL(previewUrl);
    previewUrl = null; stopCamera(); emit(null);
    if (!photoButton.disabled) hint.textContent = t('Choose an image or take a photo · automatic optimization', 'اختر صورة أو التقطها؛ يتم تحسينها تلقائياً.');
  }
  async function preparePhoto(file) {
    clearPhoto();
    const version = photoVersion;
    if (!file) return;
    try {
      if (file.size > 40 * 1024 * 1024) throw Error('Image too large');
      const bitmap = await createImageBitmap(file);
      const canvas = document.createElement('canvas'), scale = Math.min(1, 1600 / Math.max(bitmap.width, bitmap.height));
      canvas.width = Math.max(1, Math.round(bitmap.width * scale));
      canvas.height = Math.max(1, Math.round(bitmap.height * scale));
      const ctx = canvas.getContext('2d'); ctx.fillStyle = '#fff'; ctx.fillRect(0,0,canvas.width,canvas.height);
      ctx.drawImage(bitmap,0,0,canvas.width,canvas.height); bitmap.close();
      const blob = await new Promise(resolve => canvas.toBlob(resolve,'image/jpeg',0.85));
      if (!blob || blob.size > 4 * 1024 * 1024) throw Error('Unable to optimize image');
      if (version !== photoVersion) return;
      previewUrl = URL.createObjectURL(blob); thumb.src = previewUrl;
      byId('aiPhotoName').textContent = file.name || t('Camera photo','صورة الكاميرا');
      preview.hidden = false; byId('aiPhotoEmpty').hidden = true; byId('aiPhotoButtonLabel').textContent=t('Replace photo','استبدال الصورة'); hint.textContent = t('Photo ready to analyze.','الصورة جاهزة للتحليل.'); emit(blob);
    } catch {
      if (version === photoVersion) hint.textContent = t('Unable to read this image. Choose JPG or PNG.','تعذر قراءة الصورة. اختر ملف JPG أو PNG.');
    }
  }
  feature.addEventListener('change', () => { panel.hidden = feature.value !== 'ImageAnalysis'; if (panel.hidden) clearPhoto(); });
  device.addEventListener('change', clearPhoto);
  photoButton.addEventListener('click', () => { if (!busy() && !photoButton.disabled) input.click(); });
  input.addEventListener('change', () => { if (!busy()) preparePhoto(input.files[0]); });
  byId('aiPhotoRemove').addEventListener('click', () => { if (!busy()) clearPhoto(); });
  cameraButton.addEventListener('click', async () => {
    if (busy() || cameraButton.disabled) return;
    clearPhoto(); const version = photoVersion;
    try {
      const next = await navigator.mediaDevices.getUserMedia({video:{facingMode:{ideal:'environment'}},audio:false});
      if (version !== photoVersion || busy()) { next.getTracks().forEach(track => track.stop()); return; }
      stream = next; camera.srcObject = stream; byId('aiCameraPanel').hidden = false;
    } catch { hint.textContent = t('Camera unavailable. Check permissions or upload a photo.', 'الكاميرا غير متاحة. تحقق من الأذونات أو ارفع صورة.'); }
  });
  byId('aiCameraCancel').addEventListener('click',stopCamera);
  byId('aiCameraCapture').addEventListener('click',()=>{
    if (busy() || !camera.videoWidth) return;
    const canvas=document.createElement('canvas');canvas.width=camera.videoWidth;canvas.height=camera.videoHeight;
    canvas.getContext('2d').drawImage(camera,0,0);stopCamera();
    canvas.toBlob(blob=>{if(blob && !busy())preparePhoto(new File([blob],'Camera photo.jpg',{type:'image/jpeg'}));},'image/jpeg',0.9);
  });
  window.addEventListener('pagehide',stopCamera);
})();
