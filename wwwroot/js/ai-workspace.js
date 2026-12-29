// Standalone analysis tools: no conversation DOM or chat state.
(() => {
  const byId = id => document.getElementById(id);
  const panel = byId('aiConsultationPanel'), select = byId('aiFeature'), device = byId('chatDevice');
  const token = byId('aiReportToken')?.querySelector('[name=__RequestVerificationToken]');
  if (!panel || !select || !device || !token) return;
  const cards = [...byId('aiFeatureCards').querySelectorAll('[data-feature]')];
  const workspace = byId('aiReportWorkspace'), run = byId('aiAnalyze');
  const report = byId('aiReportResult'), status = byId('aiReportStatus'), quoteFields = byId('aiQuoteFields');
  const repair = byId('aiRepairQuote'), replacement = byId('aiReplacementQuote');
  const scope = byId('companyAiScope');
  const ar = document.documentElement.lang.toLowerCase().startsWith('ar');
  const t = (en, arabic) => ar ? arabic : en;
  const modes = {
    MaintenanceAdvice: ['Smart Maintenance', 'Get preventive recommendations; Premium also analyzes recorded service history.', 'الصيانة الذكية', 'احصل على توصيات وقائية، وتحليل سجل الصيانة للباقة المميزة.', t('Analyze maintenance', 'تحليل الصيانة')],
    RepairOrReplace: ['Repair or replace', 'Compare recorded costs, device age and available quotes.', 'إصلاح أم استبدال', 'قارن التكاليف المسجلة وعمر الجهاز وعروض الأسعار المتوفرة.', t('Analyze options', 'تحليل الخيارات')],
    ImageAnalysis: ['Photo analysis', 'Upload a device photo to identify visible issues and safe next steps.', 'تحليل الصور', 'ارفع صورة الجهاز لتحليل المشكلات الظاهرة والخطوات الآمنة التالية.', t('Analyze image', 'تحليل الصورة')]
  };
  const reportMode = () => !!modes[select.value]?.[4];
  let photoBlob = null, entitlement = null, running = false, lastResult = null, reportAr = ar, translating = false;

  function showStatus(text, isError = false) {
    status.textContent = text;
    status.hidden = !text;
    status.classList.toggle('is-error', isError);
  }
  function clearResult() {
    report.hidden = true;
    lastResult = null;
    byId("aiTranslationStatus").hidden = true;
    byId('aiReportAnswer').replaceChildren();
    byId('aiReportFacts').replaceChildren();
    byId('aiReportCompare').replaceChildren();
    byId('aiReportService').hidden = true;
    showStatus('');
  }
  function updateRun() {
    const image = select.value === 'ImageAnalysis';
    run.disabled = running || !device.value || !entitlement ||
      entitlement.remaining <= 0 || !!select.selectedOptions[0]?.disabled || (image && !photoBlob);
    const hint = !device.value ? t('Choose your device first.', 'اختر الجهاز أولاً.')
      : !entitlement ? t('Checking AI access…', 'جارٍ التحقق من صلاحية الذكاء الاصطناعي…')
      : entitlement.remaining <= 0 ? t('Daily limit reached.', 'تم بلوغ الحد اليومي.')
      : select.selectedOptions[0]?.disabled ? t('Premium access required.', 'تتطلب هذه الميزة الباقة المميزة.')
      : image && !photoBlob ? t('Upload or capture an image to continue.', 'ارفع أو التقط صورة للمتابعة.')
      : t('Runs one analysis using the selected device.', 'يتم إجراء تحليل واحد للجهاز المحدد.');
    byId('aiAnalysisHint').textContent = hint;
  }
  function update() {
    const mode = modes[select.value];
    if (!mode) return;
    const isImage = select.value === 'ImageAnalysis';
    workspace.dataset.mode = select.value;
    cards.forEach(card => {
      const active = card.dataset.feature === select.value;
      card.classList.toggle('active', active);
      card.setAttribute('aria-pressed', String(active));
    });
    byId('aiModeTitle').textContent = mode[ar ? 2 : 0];
    byId('aiModeDescription').textContent = mode[ar ? 3 : 1];
    byId('aiAnalyzeLabel').textContent = mode[4] || '';
    workspace.hidden = false;
    quoteFields.hidden = select.value !== 'RepairOrReplace';
    panel.querySelector('.hm-ai-input-area').hidden = !isImage;
    panel.querySelector('.hm-photo-tools').hidden = !isImage;
    byId('aiImagePanel').hidden = !isImage;
    const insights = byId('aiMaintenanceInsights');
    if (insights) insights.hidden = select.value !== 'MaintenanceAdvice';
    if (!running) clearResult();
    updateRun();
  }
  cards.forEach(card => {
    if (ar && modes[card.dataset.feature]) card.querySelector('span').textContent = modes[card.dataset.feature][2];
    card.addEventListener('click', () => {
      if (running) return;
      const option = [...select.options].find(o => o.value === card.dataset.feature);
      if (!option) return;
      if (option.disabled) { panel.querySelector('.ai-plan-details').open = true; return; }
      if (select.value === option.value) return;
      select.value = option.value;
      select.dispatchEvent(new Event('change'));
    });
  });
  select.addEventListener('change', update);
  device.addEventListener('change', () => {
    repair.value = replacement.value = '';
    if (!running) clearResult();
    updateRun();
  });
  [repair, replacement].forEach(input => input.addEventListener('input', () => { if (!running) clearResult(); }));
  window.addEventListener('hm-ai-analysis-photo', e => {
    photoBlob = e.detail?.blob || null;
    if (!running && reportMode()) clearResult();
    updateRun();
  });
  window.addEventListener('hm-ai-status', e => { entitlement = e.detail; updateRun(); });

  function setBusy(value) {
    running = value;
    // No concurrent mode or device changes.
    device.disabled = select.disabled = value;
    repair.disabled = replacement.disabled = value;
    ['aiPhotoRemove', 'aiCameraCapture', 'aiCameraCancel'].forEach(id => { byId(id).disabled = value; });
    panel.setAttribute('aria-busy', String(value));
    cards.forEach(card => card.classList.toggle('hm-analysis-busy', value));
    updateRun();
  }
  function readPhoto(blob) {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(String(reader.result).split(',')[1]);
      reader.onerror = reject;
      reader.readAsDataURL(blob);
    });
  }
  function node(tag, className, text) {
    const el = document.createElement(tag);
    if (className) el.className = className;
    if (text != null) el.textContent = text;
    return el;
  }
  const rt = (en, arabic) => reportAr ? arabic : en;
  const value = v => v == null || v === '' ? rt('Not recorded','غير مسجل') : String(v);
  const money = v => v == null ? rt('Not supplied','غير متوفر') : Number(v).toLocaleString('en-JO', {maximumFractionDigits:2})+' '+rt('JOD','د.أ');
  const warrantyLabel = w => w === 'Under warranty' ? rt('Under warranty','تحت الكفالة') : w === 'Expired' ? rt('Warranty expired','الكفالة منتهية') : rt('Unknown','غير محددة');
  function fact(target, title, amount) {
    const item=node('div','hm-analysis-fact');
    item.append(node('span','',title),node('strong','',amount));target.append(item);
  }
  function section(target, heading, text) {
    if (!text || !String(text).trim()) return;
    const item=node('section','hm-report-text-section');
    item.append(node('h4','',heading));
    const content=node('div','hm-report-copy');
    for (const raw of String(text).split('\n')) {
      const line=raw.trim().replace(/^#{1,6}\s+/,'').replace(/\*\*/g,'');
      if(line) content.append(node('p','',line));
    }
    item.append(content);target.append(item);
  }
  function renderComparison(result) {
    const target=byId('aiReportCompare');target.replaceChildren();
    const r=result.currentRepairQuote,n=result.currentReplacementQuote;
    const max=Math.max(r??0,n??0,1);
    const grid=node('div','hm-quote-cards');
    for (const [label,amount,kind] of [[rt('Repair','الإصلاح'),r,'repair'],[rt('Replace','الاستبدال'),n,'replacement']]) {
      const item=node('div','hm-quote-card');
      item.append(node('span','',label),node('strong','',money(amount)));
      if (amount!=null) {
        const bar=node('div','hm-analysis-bar '+(kind==='replacement'?'is-replacement':''));
        const fill=node('span');fill.style.width=Math.max(0,Math.min(100,amount/max*100))+'%';bar.append(fill);item.append(bar);
      }
      grid.append(item);
    }
    target.append(grid);
    if(r!=null&&n!=null){
      const row=node('div','hm-cost-difference');
      row.append(node('strong','',money(Math.abs(n-r))),node('span','',rt('Upfront cost difference','فرق التكلفة الأولية')));
      target.append(row);
    }
    target.append(node('p','hm-estimate-note',rt('Customer-provided estimates. Actual prices may differ.','تقديرات أدخلها المستخدم. قد تختلف الأسعار الفعلية.')));
    target.hidden=false;
  }
  function renderResult(result, mode, sections) {
    const content=byId('aiReportContent'), summary=byId('aiReportSummary'), facts=byId('aiReportFacts'), answer=byId('aiReportAnswer');
    const details=byId('aiReportDetails'), detailsBody=byId('aiReportDetailsBody'), compare=byId('aiReportCompare');
    content.dir=reportAr?'rtl':'ltr';
    byId('aiReportTitle').textContent=modes[mode][reportAr?2:0]+rt(' report',' — التقرير');
    byId('aiReportDevice').textContent=result.deviceName||device.selectedOptions[0]?.dataset.name||'';
    byId('aiReportTranslateLabel').textContent=reportAr?'English':'العربية';
    byId('aiReportTranslate').hidden=!result.reportId;
    summary.replaceChildren();facts.replaceChildren();answer.replaceChildren();compare.replaceChildren();detailsBody.replaceChildren();
    summary.hidden=facts.hidden=compare.hidden=details.hidden=true;
    summary.dataset.kind='neutral';
    const setSummary=(title,kind,text='')=>{
      summary.dataset.kind=kind;
      const icon=node('i','bi '+(kind==='warning'?'bi-exclamation-triangle':kind==='positive'?'bi-check-circle-fill':'bi-info-circle'));
      icon.setAttribute('aria-hidden','true');
      const body=node('div');body.append(node('h3','',title));if(text)body.append(node('p','',text));
      summary.append(icon,body);summary.hidden=false;
    };
    const addFact=(label,v)=>fact(facts,label,v);
    if(mode==='RepairOrReplace'){
      const rec=result.recommendation;
      const heading=rec==='repair'?rt('Repair recommended','التوصية: الإصلاح'):rec==='replace'?rt('Replacement recommended','التوصية: الاستبدال'):rt('More information needed','المعلومات غير كافية للتوصية');
      setSummary(heading,rec==='insufficient_information'?'warning':rec==='repair'?'positive':'neutral',sections[0]||'');
      renderComparison(result);
      if(result.repairRatio!=null)addFact(rt('Repair / replacement cost','نسبة تكلفة الإصلاح إلى الاستبدال'),Number(result.repairRatio).toLocaleString('en-JO',{maximumFractionDigits:2})+'%');
      addFact(rt('Device age','عمر الجهاز'),result.ageDays==null?value(null):result.ageDays+' '+rt('days','يوم'));
      addFact(rt('Warranty','الكفالة'),warrantyLabel(result.warrantyStatus));
      if(result.totalPaid!=null)addFact(rt('Recorded paid services','الخدمات المدفوعة المسجلة'),money(result.totalPaid));
      facts.hidden=false;
      section(answer,rt('Uncertainty','نقاط عدم اليقين'),sections[3]);
      byId('aiReportDetailsLabel').textContent=rt('More report details','تفاصيل إضافية للتقرير');
      section(detailsBody,rt('Missing information','المعلومات الناقصة'),sections[1]);
      section(detailsBody,rt('Conditions','شروط التوصية'),sections[2]);
      details.hidden=!detailsBody.childElementCount;
      byId('aiReportNote').textContent=result.warrantyStatus==='Under warranty'?rt('Check warranty coverage before paying for a repair.','تحقق من تغطية الكفالة قبل الدفع للإصلاح.'):rt('Confirm the exact fault and final estimate before deciding.','تأكد من العطل والتكلفة النهائية قبل اتخاذ القرار.');
    }else if(mode==='MaintenanceAdvice'){
      const overdue=result.overdueDays, due=result.dueDate;
      setSummary(overdue>0?rt('Scheduled maintenance overdue','موعد الصيانة متأخر'):due?rt('Scheduled maintenance','موعد الصيانة المسجل'):rt('Preventive maintenance advice','توصيات الصيانة الوقائية'),overdue>0?'warning':due?'positive':'neutral',due?rt('Next recorded date: ','الموعد المسجل القادم: ')+due:rt('No maintenance date is available in this report.','لا يوجد موعد صيانة متاح في هذا التقرير.'));
      addFact(rt('Last recorded service','آخر خدمة مسجلة'),value(result.lastRecordedService));
      addFact(rt('Scheduled maintenance','موعد الصيانة'),value(due));
      addFact(rt('Warranty','الكفالة'),warrantyLabel(result.warrantyStatus));
      if(result.completedServices!=null)addFact(rt('Completed services','الخدمات المكتملة'),value(result.completedServices));
      facts.hidden=false;
      section(answer,rt('Recommended maintenance','توصيات الصيانة'),sections[0]);
      byId('aiReportNote').textContent=result.feature==='MaintenanceAdvice'?rt('Preventive advice; recorded-history analysis requires Premium.','توصيات وقائية؛ تحليل السجل يتطلب الباقة المميزة.'):rt('Recorded schedule and AI advice are not a physical inspection.','الجدول والتوصيات لا يغنيان عن المعاينة الفعلية.');
    }else{
      setSummary(result.danger?rt('Safety concern','تنبيه للسلامة'):result.offerService?rt('Professional inspection recommended','يوصى بفحص مختص'):rt('Visual assessment','التقييم البصري'),result.danger||result.offerService?'warning':'neutral');
      section(answer,rt('Visible findings','الملاحظات الظاهرة'),sections[0]);
      section(answer,rt('Possible cause','السبب المحتمل'),sections[1]);
      section(answer,rt('Recommended action','الإجراء الموصى به'),sections[2]);
      byId('aiReportNote').textContent=rt('Visual findings are preliminary, not a confirmed diagnosis.','الملاحظات البصرية أولية وليست تشخيصاً مؤكداً.');
    }
    answer.hidden=!answer.childElementCount;
    const service=byId('aiReportService');
    const offer=result.offerService||(mode==='RepairOrReplace'&&result.recommendation==='repair');
    service.hidden=!offer;
    if(offer){
      const url=new URL(panel.dataset.serviceUrl,location.origin);
      url.searchParams.set('deviceId',String(result.deviceId));
      if(scope?.dataset.locationId)url.searchParams.set('locationId',scope.dataset.locationId);
      service.href=url.href;
      service.textContent=result.warrantyStatus==='Under warranty'?rt('Request authorized service center','طلب مركز صيانة معتمد'):result.warrantyStatus==='Expired'?rt('Request a technician','طلب فني'):rt('Request service','طلب صيانة');
    }
    report.hidden=false;
  }
  byId('aiReportTranslate').addEventListener('click',async()=>{
    if(!lastResult||translating||running)return;
    const snapshot=lastResult,button=byId('aiReportTranslate'),status=byId('aiTranslationStatus'),target=reportAr?'en':'ar';
    translating=true;button.disabled=true;status.hidden=false;status.textContent=t('Translating the existing report…','جارٍ ترجمة التقرير الحالي…');
    try{
      let parts=snapshot.languages[target];
      if(!parts){
        const response=await fetch(panel.dataset.translateUrl,{method:'POST',credentials:'same-origin',
          headers:{'Content-Type':'application/json',RequestVerificationToken:token.value},
          body:JSON.stringify({reportId:snapshot.result.reportId,language:target})});
        if(!response.ok)throw Error();
        const data=await response.json();
        if(!Array.isArray(data.sections)||data.sections.length!==snapshot.result.sections.length||!data.sections.every(x=>typeof x==='string'))throw Error();
        parts=snapshot.languages[target]=data.sections;
      }
      if(lastResult!==snapshot)return;
      reportAr=target==='ar';renderResult(snapshot.result,snapshot.mode,parts);status.hidden=true;
    }catch{
      if(lastResult===snapshot)status.textContent=t('Translation unavailable. The original report is unchanged.','تعذرت الترجمة. التقرير الأصلي لم يتغير.');
    }finally{translating=false;button.disabled=false;}
  });
  run.addEventListener('click', async () => {
    if (!reportMode() || run.disabled || running) return;
    const mode = select.value, blob = photoBlob;
    if (mode === 'RepairOrReplace' && (!repair.checkValidity() || !replacement.checkValidity() ||
      (replacement.value !== '' && Number(replacement.value) <= 0))) {
      showStatus(t('Enter valid prices. Replacement must be greater than zero.', 'أدخل أسعاراً صحيحة، ويجب أن يكون سعر الاستبدال أكبر من صفر.'), true);
      return;
    }
    if (mode === 'ImageAnalysis' && !blob) return;
    clearResult();
    setBusy(true);
    showStatus(t('Analyzing your device… This can take a moment.', 'جارٍ تحليل الجهاز… قد يستغرق ذلك بعض الوقت.'));
    try {
      const payload = { question: 'Analyze selected device.', deviceId: Number(device.value), feature: mode, conversationId: null,
        language: ar ? 'ar' : 'en', locationId: scope?.dataset.locationId ? Number(scope.dataset.locationId) : null,
        image: mode === 'ImageAnalysis' ? await readPhoto(blob) : null,
        repairQuote: mode === 'RepairOrReplace' && repair.value !== '' ? Number(repair.value) : null,
        replacementQuote: mode === 'RepairOrReplace' && replacement.value !== '' ? Number(replacement.value) : null };
      const response = await fetch(panel.dataset.analysisUrl, {method:'POST', credentials:'same-origin',
        headers:{'Content-Type':'application/json', RequestVerificationToken:token.value},
        body:JSON.stringify(payload)});
      const result = await response.json().catch(() => ({}));
      if (!response.ok || !result.answer) {
        showStatus(result.answer || t('Unable to complete analysis. Please try again.', 'تعذر إكمال التحليل، حاول مرة أخرى.'), true);
        return;
      }
      if (!Array.isArray(result.sections)) throw Error('Invalid report');
      reportAr=ar;
      lastResult={result,mode,languages:{[ar?'ar':'en']:result.sections}};
      showStatus('');
      renderResult(result,mode,result.sections);
      report.focus({preventScroll:true});
    } catch {
      showStatus(t('Unable to get an analysis. Check that Ollama is running and try again.', 'تعذر الحصول على التحليل. تأكد من تشغيل Ollama وحاول مجدداً.'), true);
    } finally {
      setBusy(false);
      // Wait for refreshed entitlement before enabling another billable action.
      entitlement = null;
      updateRun();
      window.dispatchEvent(new Event('hm-ai-usage-changed'));
    }
  });
  const params = new URLSearchParams(location.search);
  const requested = params.get('feature') === 'MaintenanceHistoryAnalysis' ? 'MaintenanceAdvice' : params.get('feature');
  if (requested && Object.hasOwn(modes, requested)) select.value = requested;
  const requestedDeviceId = params.get('deviceId');
  if (requestedDeviceId && [...device.options].some(o => o.value === requestedDeviceId)) device.value = requestedDeviceId;
  update();
})();
