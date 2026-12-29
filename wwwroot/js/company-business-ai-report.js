(() => {
    const byId=id=>document.getElementById(id);
    const tab=byId('businessReportTab'), panel=byId('aiConsultationPanel'), area=byId('companyBusinessReport');
    if(!tab||!panel||!area)return;
    const branch=byId('businessReportBranch'),run=byId('businessReportRun'),status=byId('businessReportStatus'),hint=byId('businessReportHint');
    const result=byId('businessReportResult'),content=byId('businessReportContent'),token=byId('aiReportToken').querySelector('[name=__RequestVerificationToken]');
    const standard=[...byId('aiFeatureCards').querySelectorAll('[data-feature]')],select=byId('aiFeature');
    const deviceElements=[panel.querySelector('.chat-device-row'),panel.querySelector('.ai-feature-content'),byId('aiReportWorkspace')];
    const scope=byId('companyAiScope'),alerts=byId('aiMaintenanceInsights');
    const ar=document.documentElement.lang.toLowerCase().startsWith('ar');const t=(en,a)=>ar?a:en;
    let reportAr=ar,active=false,running=false,entitlement=null,snapshot=null;
    const rt=(en,a)=>reportAr?a:en;
    const money=v=>v==null?rt('Not set','غير محددة'):Number(v).toLocaleString('en-JO',{minimumFractionDigits:2,maximumFractionDigits:2})+' JOD';
    const date=v=>v?String(v).slice(0,10):rt('Not recorded','غير مسجل');
    const el=(tag,cls,text)=>{const n=document.createElement(tag);if(cls)n.className=cls;if(text!=null)n.textContent=text;return n;};
    const section=(title,desc='')=>{const n=el('section','hm-business-section');n.append(el('h3','',title));if(desc)n.append(el('p','',desc));return n;};
    function showStatus(text='',error=false){status.textContent=text;status.hidden=!text;status.classList.toggle('is-error',error)}
    function updateRun(){
        run.disabled=running||!entitlement||!entitlement.hasAdvancedAccess||entitlement.remaining<=0;
        hint.textContent=!entitlement?t('Checking AI access…','جارٍ التحقق من صلاحية الذكاء الاصطناعي…'):
            !entitlement.hasAdvancedAccess?t('Business analysis requires Premium access.','تحليل الشركة يتطلب الباقة المميزة.'):
            entitlement.remaining<=0?t('Daily AI limit reached.','تم بلوغ الحد اليومي.'):
            t('Uses one AI request. Includes recorded company data only.','يستخدم طلب ذكاء اصطناعي واحدًا ويعتمد على سجلات الشركة فقط.');
        tab.setAttribute('aria-disabled',String(running));
    }
    function activate(){
        if(running||panel.getAttribute('aria-busy')==='true')return;
        active=true;tab.classList.add('active');tab.setAttribute('aria-pressed','true');
        standard.forEach(b=>{b.classList.remove('active');b.setAttribute('aria-pressed','false')});
        deviceElements.forEach(e=>e.hidden=true);if(scope)scope.hidden=true;if(alerts)alerts.hidden=true;
        area.hidden=false;updateRun();
    }
    function deactivate(e){
        if(running){e.preventDefault();e.stopImmediatePropagation();return;}
        if(!active)return;
        const target=e.currentTarget,option=[...select.options].find(o=>o.value===target.dataset.feature);
        if(option?.disabled){panel.querySelector('.ai-plan-details').open=true;e.preventDefault();e.stopImmediatePropagation();return;}
        active=false;area.hidden=true;tab.classList.remove('active');tab.setAttribute('aria-pressed','false');
        deviceElements.forEach(x=>x.hidden=false);if(scope)scope.hidden=false;
        if(alerts)alerts.hidden=select.value!=='MaintenanceAdvice';
        if(select.value===target.dataset.feature){target.classList.add('active');target.setAttribute('aria-pressed','true');}
    }
    tab.addEventListener('click',activate);
    standard.forEach(b=>b.addEventListener('click',deactivate,true));
    window.addEventListener('hm-ai-status',e=>{entitlement=e.detail;if(active&&alerts)alerts.hidden=true;updateRun()});
    branch.addEventListener('change',()=>{snapshot=null;result.hidden=true;showStatus();});
    function kpi(parent,label,value,primary=false){
        const n=el('div','hm-business-kpi'+(primary?' is-primary':''));n.append(el('span','',label),el('strong','',value));parent.append(n);
    }
    function chart(title,desc,branches,metric,isMoney){
        const n=section(title,desc),rows=el('div','hm-business-chart-rows'+(!isMoney?' is-repairs':''));
        const sorted=[...branches].sort((a,b)=>b[metric]-a[metric]);const max=Math.max(1,...sorted.map(b=>b[metric]));
        if(snapshot.allBranches && sorted.length>1 && sorted[0][metric]>0){
            const top=sorted[0][metric],names=sorted.filter(b=>b[metric]===top).map(b=>b.name).join(' / ');
            const prefix=isMoney?rt('Highest spending: ','الأعلى إنفاقًا: '):rt('Most repairs: ','الأكثر إصلاحًا: ');
            n.append(el('p','hm-business-chart-highlight',prefix+names+' — '+(isMoney?money(top):top)));
        }
        for(const b of sorted){
            const row=el('div'),label=el('div','hm-business-bar-label');label.append(el('span','',b.name),el('strong','',isMoney?money(b[metric]):b[metric]));
            const bar=el('div','hm-business-bar');const fill=el('span');fill.style.width=Math.max(0,b[metric]/max*100)+'%';bar.append(fill);
            row.append(label,bar);rows.append(row);
        }
        if(!sorted.length)rows.append(el('p','hm-business-empty',rt('No branch records.','لا توجد سجلات فروع.')));
        n.append(rows);return n;
    }
    function budgetUsage(b){
        const state=b.budgetUsageState, pct=b.budgetUsedPercent;
        const node=el('div','hm-budget-usage is-'+state);
        if(pct==null){
            node.append(el('span','',state==='unset'?rt('Not set','غير محددة'):state==='danger'?rt('Over budget','تجاوز الميزانية'):rt('Zero budget','ميزانية صفرية')));
            return node;
        }
        node.append(el('strong','',Number(pct).toLocaleString('en-JO',{maximumFractionDigits:1})+'%'));
        const bar=el('progress');bar.max=100;bar.value=Math.max(0,Math.min(100,pct));
        bar.setAttribute('aria-label',rt('Budget used (%)','نسبة استهلاك الميزانية'));
        node.append(bar);
        if(state==='danger')node.append(el('small','',b.paid>b.budget?rt('Over budget','تجاوز الميزانية'):rt('Budget reached','بلوغ الميزانية')));
        else if(state==='warning')node.append(el('small','',rt('Near budget limit','قرب بلوغ الميزانية')));
        return node;
    }
    function table(headers, rows){
        const scroll=el('div','hm-business-scroll'),table=el('table','hm-business-table'),head=el('thead'),tr=el('tr'),body=el('tbody');
        headers.forEach(h=>{const th=el('th','',h);th.scope='col';tr.append(th);});head.append(tr);
        rows.forEach(row=>{const tr=el('tr');row.forEach(v=>{const td=el('td','',v instanceof Node?null:typeof v==='object'&&v!==null?v.text:v);if(v instanceof Node)td.append(v);if(v?.warning)td.classList.add('hm-business-over');tr.append(td)});body.append(tr);});
        table.append(head,body);scroll.append(table);return scroll;
    }
    function detail(parent,title,list,total,metric,metricLabel){
        const d=el('details','hm-business-detail');d.append(el('summary','',title+(total!=null?' ('+total+')':'')));
        if(!list.length)d.append(el('p','hm-business-empty',rt('No matching recorded devices.','لا توجد أجهزة مسجلة مطابقة.')));
        else{
            d.append(table([rt('Equipment','الجهاز'),rt('Branch','الفرع'),metricLabel],list.map(a=>[a.name,a.branch,metric(a)])));
            if(total>list.length||total==null)d.append(el('p','hm-business-empty',rt('Showing up to 10 devices.','يُعرض حتى 10 أجهزة.')));
        }
        parent.append(d);
    }
    function render(){
        if(!snapshot)return;
        result.setAttribute("data-hm-no-translate","");
        const r=snapshot;result.dir=reportAr?'rtl':'ltr';content.replaceChildren();
        byId('businessReportTitle').textContent=rt('Business analytics report','تقرير تحليل الشركة');
        const scopeName=r.allBranches?rt('All branches','جميع الفروع'):r.scope;
        byId('businessReportPeriod').textContent=r.company+' · '+scopeName+' · '+String(r.today).slice(0,7);
        byId('businessReportLanguage').querySelector('span').textContent=reportAr?'English':'العربية';
        const dl=byId('businessReportDownload'),url=new URL(area.dataset.pdfUrl,location.origin);url.searchParams.set('reportId',r.reportId);url.searchParams.set('language',reportAr?'ar':'en');dl.href=url.href;
        dl.querySelector('span').textContent=rt('Download PDF','تنزيل PDF');
        const kpis=el('div','hm-business-kpis');
        kpi(kpis,rt('Paid this month','المدفوع هذا الشهر'),money(r.monthlyPaid),true);
        kpi(kpis,rt('Registered equipment','الأجهزة المسجلة'),r.deviceCount);
        kpi(kpis,rt('Completed repairs this month','الإصلاحات المكتملة هذا الشهر'),r.monthlyRepairs);
        kpi(kpis,rt('Open requests','الطلبات المفتوحة'),r.openRequests);
        content.append(kpis);
        const charts=el('div','hm-business-charts');
        charts.append(chart(rt('Maintenance spending','مصاريف الصيانة'),rt('Confirmed payments this month (JOD)','المدفوعات المؤكدة هذا الشهر (دينار)'),r.branches,'paid',true),
            chart(rt('Completed repairs','الإصلاحات المكتملة'),rt('Number of repairs this month','عدد الإصلاحات هذا الشهر'),r.branches,'repairsThisMonth',false));
        content.append(charts);
        const recommendations=section(rt('AI recommendations','توصيات الذكاء الاصطناعي'),rt('Prioritized from recorded company evidence, not assumed faults.','مرتبة حسب الأولوية اعتمادًا على السجلات، دون افتراض أعطال.'));
        const recList=el('div','hm-business-recommendations');
        for(const a of r.recommendations){const row=el('article','hm-business-recommendation'),icon=el('i','bi bi-check2-circle');icon.setAttribute('aria-hidden','true');
            const body=el('div');body.append(el('h4','',reportAr?a.titleAr:a.title),el('p','evidence',reportAr?a.evidenceAr:a.evidence),el('p','',reportAr?a.detailAr:a.detail));row.append(icon,body);recList.append(row);}
        recommendations.append(recList);content.append(recommendations);
        const comp=section(rt('Branch performance & budget','أداء الفروع والميزانية'),rt('Current-month payments and recorded budget limits.','مدفوعات الشهر الحالي وحدود الميزانيات المسجلة.'));
        comp.append(table([rt('Branch','الفرع'),rt('Devices','الأجهزة'),rt('Repairs','الإصلاحات'),rt('Paid','المدفوع'),rt('Budget','الميزانية'),rt('Budget used (%)','نسبة استهلاك الميزانية'),rt('Remaining','المتبقي')],
            r.branches.map(b=>[b.name,b.devices,b.repairsThisMonth,money(b.paid),money(b.budget),budgetUsage(b),b.budget==null?money(null):{text:money(b.budget-b.paid),warning:b.budget<b.paid}])));
        content.append(comp);
        const attention=section(rt('Equipment needing attention','الأجهزة التي تحتاج متابعة'),rt('Lifetime repairs, maintenance dates and warranty deadlines.','إصلاحات تاريخية ومواعيد الصيانة وانتهاء الكفالات.'));
        const stats=el('div','hm-business-alerts');
        for(const [label,n] of [[rt('Repeated repairs','إصلاحات متكررة'),r.repeatedCount],[rt('Overdue maintenance','صيانة متأخرة'),r.overdueCount],[rt('Warranty ends in 30 days','كفالات تنتهي خلال 30 يومًا'),r.warrantySoonCount],[rt('Over-budget branches','فروع تجاوزت الميزانية'),r.budgetExceededCount]]){
            const cell=el('div','hm-business-alert'+(n>0?' has-alert':''));cell.append(el('strong','',n),el('span','',label));stats.append(cell);}
        attention.append(stats);
        detail(attention,rt('Repeatedly repaired equipment','الأجهزة متكررة الإصلاح'),r.repeated,r.repeatedCount,a=>a.repairs,rt('Lifetime repairs','الإصلاحات التاريخية'));
        detail(attention,rt('High-cost equipment','الأجهزة الأعلى تكلفة'),r.highCost,null,a=>money(a.paid),rt('Lifetime paid','المدفوع تاريخيًا'));
        detail(attention,rt('Overdue maintenance','الصيانة المتأخرة'),r.overdue,r.overdueCount,a=>date(a.due),rt('Maintenance due','موعد الصيانة'));
        detail(attention,rt('Expiring warranties','الكفالات القريبة من الانتهاء'),r.warrantySoon,r.warrantySoonCount,a=>date(a.warranty),rt('Warranty end','انتهاء الكفالة'));
        content.append(attention,el('p','hm-business-footnote',rt('Payment totals are based on confirmed records. Lifetime values cover recorded service history. Missing data is not assumed; recommendations do not replace inspection.','المبالغ تعتمد على المدفوعات المؤكدة. القيم التاريخية تشمل سجل الخدمات المسجل. لا تُفترض البيانات الناقصة، والتوصيات لا تغني عن الفحص.')));
        result.hidden=false;
    }
    byId('businessReportLanguage').addEventListener('click',()=>{reportAr=!reportAr;render()});
    run.addEventListener('click',async()=>{
        if(run.disabled||running||!active)return;
        running=true;branch.disabled=true;panel.setAttribute('aria-busy','true');standard.forEach(b=>b.classList.add('hm-analysis-busy'));
        snapshot=null;result.hidden=true;updateRun();showStatus(t('Analyzing company records…','جارٍ تحليل سجلات الشركة…'));
        try{
            const body=new FormData();body.set('__RequestVerificationToken',token.value);if(branch.value)body.set('locationId',branch.value);
            const response=await fetch(area.dataset.url,{method:'POST',body,credentials:'same-origin',cache:'no-store'});
            const data=await response.json().catch(()=>({}));
            if(!response.ok||!data.reportId||!Array.isArray(data.recommendations))throw Error(data.answer||t('Unable to analyze company records.','تعذر تحليل سجلات الشركة.'));
            snapshot=data;reportAr=ar;showStatus();render();result.focus({preventScroll:true});
        }catch(e){showStatus(e.message||t('Unable to generate analysis.','تعذر إنشاء التحليل.'),true);}
        finally{running=false;branch.disabled=false;panel.setAttribute('aria-busy','false');standard.forEach(b=>b.classList.remove('hm-analysis-busy'));entitlement=null;updateRun();window.dispatchEvent(new Event('hm-ai-usage-changed'));}
    });
    if(new URLSearchParams(location.search).get('feature')==='BusinessAI')activate();
    updateRun();
})();
