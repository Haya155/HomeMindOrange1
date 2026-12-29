(function () {
  const catalog = {
    'device-management': {
      title: 'Device Management', icon: 'bi-cpu',
      intro: 'Keep the important details for each device in one place.',
      features: ['Save brand, model, serial number, and location.', 'Keep purchase and warranty details.', 'Open the device record whenever you need it.'],
      note: 'For home equipment and organization assets.', target: '/my-devices', companyTarget: '/company-equipment'
    },
    'ai-troubleshooting': {
      title: 'AI Troubleshooting', icon: 'bi-robot',
      intro: 'Describe the problem and continue the conversation step by step.',
      features: ['Ask follow-up questions.', 'Try safe initial checks.', 'Know when professional help is needed.'],
      note: 'AI guidance is an initial assessment, not a confirmed diagnosis.', target: '/ai-assistant', companyTarget: '/ai-assistant'
    },
    'technician-services': {
      title: 'Technician Services', icon: 'bi-tools',
      intro: 'Send a service request and let HOMEmind route it correctly.',
      features: ['Active warranty: the request goes to the authorized agent.', 'The center assigns a technician from its own team.', 'Expired warranty: choose an available independent technician.'],
      note: 'Start your request from Live Service.', target: '/live-dispatch', companyTarget: '/company-requests'
    },
    'maintenance-tracking': {
      title: 'Maintenance Tracking', icon: 'bi-calendar2-check',
      intro: 'See upcoming maintenance and follow active service requests.',
      features: ['Review upcoming maintenance.', 'Follow request status.', 'Keep completed work details.'],
      note: 'Company accounts can track equipment across their locations.', target: '/services-history', companyTarget: '/company-maintenance'
    },
    'warranty-reminders': {
      title: 'Warranty & Reminders', icon: 'bi-shield-check',
      intro: 'Keep warranty dates and maintenance reminders easy to find.',
      features: ['Save provider and expiry date.', 'See active and expired warranties.', 'Review upcoming maintenance reminders.'],
      note: 'The authorized agent confirms whether a fault is covered.', target: '/management/warranty', companyTarget: '/company-warranty'
    },
    'repair-vs-replace': {
      title: 'Repair vs. Replace', icon: 'bi-arrow-left-right',
      intro: 'Compare the estimated repair cost with replacement value.',
      features: ['Review previous repair costs.', 'Consider device age and repeated faults.', 'Use the comparison to support your decision.'],
      note: 'A technician inspection is needed to confirm the actual repair cost.', target: '/management/repair-replace', companyTarget: '/company-reports'
    },
    'maintenance-history': {
      title: 'Maintenance History', icon: 'bi-clock-history',
      intro: 'Keep a clear record of completed work for every device.',
      features: ['Review service dates and results.', 'See replaced parts and technician notes.', 'Understand the device’s repair history.'],
      note: 'A clear history helps with future maintenance decisions.', target: '/management/maintenance-history', companyTarget: '/company-maintenance'
    },
    'company-management': {
      title: 'Organization Management', icon: 'bi-buildings',
      intro: 'Manage equipment and service activity across multiple locations.',
      features: ['Organize devices by site.', 'Assign work to company technicians.', 'Review service requests and reports.'],
      note: 'Company accounts have a dedicated workspace.', target: '/company-dashboard', companyTarget: '/company-dashboard'
    }
  };

  const arabic = document.documentElement.lang.toLowerCase().startsWith('ar');
  const translations = {
    "Device Management": "إدارة الأجهزة",
    "Keep the important details for each device in one place.": "احتفظ بمعلومات كل جهاز المهمة في مكان واحد.",
    "Save brand, model, serial number, and location.": "احفظ العلامة والموديل والرقم التسلسلي والموقع.",
    "Keep purchase and warranty details.": "احتفظ بتفاصيل الشراء والكفالة.",
    "Open the device record whenever you need it.": "افتح سجل الجهاز عند الحاجة.",
    "For home equipment and organization assets.": "للأجهزة المنزلية ومعدات المؤسسات.",
    "AI Troubleshooting": "تشخيص الأعطال بالذكاء الاصطناعي",
    "Describe the problem and continue the conversation step by step.": "صف المشكلة وتابع المحادثة خطوة بخطوة.",
    "Ask follow-up questions.": "أجب عن أسئلة المتابعة.",
    "Try safe initial checks.": "جرّب الفحوصات الأولية الآمنة.",
    "Know when professional help is needed.": "اعرف متى تحتاج إلى فني مختص.",
    "AI guidance is an initial assessment, not a confirmed diagnosis.": "إرشاد الذكاء الاصطناعي تقييم أولي وليس تشخيصًا مؤكدًا.",
    "Technician Services": "خدمات الفنيين",
    "Send a service request and let HOMEmind route it correctly.": "أرسل طلب خدمة ليوجّهه HOMEmind إلى الجهة المناسبة.",
    "Active warranty: the request goes to the authorized agent.": "ضمن الكفالة: يصل الطلب إلى الوكيل المعتمد.",
    "The center assigns a technician from its own team.": "يعيّن المركز فنيًا من فريقه.",
    "Expired warranty: choose an available independent technician.": "بعد انتهاء الكفالة: اختر فنيًا مستقلاً متاحًا.",
    "Start your request from Live Service.": "ابدأ طلبك من صفحة طلب الخدمة.",
    "Maintenance Tracking": "متابعة الصيانة",
    "See upcoming maintenance and follow active service requests.": "اطّلع على الصيانة القادمة وتابع طلبات الخدمة النشطة.",
    "Review upcoming maintenance.": "راجع مواعيد الصيانة القادمة.",
    "Follow request status.": "تابع حالة الطلب.",
    "Keep completed work details.": "احتفظ بتفاصيل العمل المكتمل.",
    "Company accounts can track equipment across their locations.": "يمكن للشركات متابعة معداتها عبر فروعها.",
    "Warranty & Reminders": "الكفالة والتذكيرات",
    "Keep warranty dates and maintenance reminders easy to find.": "احتفظ بمواعيد الكفالة وتذكيرات الصيانة في مكان واضح.",
    "Save provider and expiry date.": "احفظ جهة الكفالة وتاريخ انتهائها.",
    "See active and expired warranties.": "راجع الكفالات السارية والمنتهية.",
    "Review upcoming maintenance reminders.": "راجع تذكيرات الصيانة القادمة.",
    "The authorized agent confirms whether a fault is covered.": "يؤكد الوكيل المعتمد ما إذا كان العطل مشمولاً بالكفالة.",
    "Repair vs. Replace": "إصلاح أم استبدال",
    "Compare the estimated repair cost with replacement value.": "قارن تكلفة الإصلاح المقدرة بقيمة الاستبدال.",
    "Review previous repair costs.": "راجع تكاليف الإصلاح السابقة.",
    "Consider device age and repeated faults.": "ضع عمر الجهاز والأعطال المتكررة في الحسبان.",
    "Use the comparison to support your decision.": "استخدم المقارنة لدعم قرارك.",
    "A technician inspection is needed to confirm the actual repair cost.": "يحتاج تحديد تكلفة الإصلاح الفعلية إلى فحص فني.",
    "Maintenance History": "سجل الصيانة",
    "Keep a clear record of completed work for every device.": "احتفظ بسجل واضح للأعمال المكتملة لكل جهاز.",
    "Review service dates and results.": "راجع تواريخ الخدمة ونتائجها.",
    "See replaced parts and technician notes.": "اطّلع على القطع المستبدلة وملاحظات الفني.",
    "Understand the device’s repair history.": "تعرّف على تاريخ إصلاح الجهاز.",
    "A clear history helps with future maintenance decisions.": "يساعد السجل الواضح في قرارات الصيانة المقبلة.",
    "Organization Management": "إدارة المؤسسة",
    "Manage equipment and service activity across multiple locations.": "أدر معدات المؤسسة وخدماتها عبر مواقع متعددة.",
    "Organize devices by site.": "نظّم الأجهزة حسب الموقع.",
    "Assign work to company technicians.": "وزّع العمل على فنيي الشركة.",
    "Review service requests and reports.": "راجع طلبات الخدمة والتقارير.",
    "Company accounts have a dedicated workspace.": "لدى حسابات الشركات مساحة عمل مخصصة."
};
  const local = value => arabic ? (translations[value] || value) : value;

  const modalEl = document.getElementById('serviceDetailModal');
  if (!modalEl || !window.bootstrap) return;
  const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
  let selectedKey = null;

  function destinationFor(item) {
    const role = sessionStorage.getItem('homemindDemoRole') || 'individual';
    return role === 'company' ? (item.companyTarget || item.target) : item.target;
  }

  function openService(key) {
    const item = catalog[key];
    if (!item) return;
    const target = destinationFor(item);
    if (sessionStorage.getItem('homemindDemoAuthenticated') !== 'true') {
      const loginUrl = new URL('/login', window.location.href);
      loginUrl.searchParams.set('serviceKey', key);
      window.location.href = loginUrl.toString();
      return;
    }
    window.location.href = target;
  }

  function showDetails(key) {
    selectedKey = key;
    const item = catalog[key];
    if (!item) return;
    document.getElementById('serviceModalTitle').textContent = local(item.title);
    document.getElementById('serviceModalIcon').innerHTML = '<i class="bi ' + item.icon + '" aria-hidden="true"></i>';
    document.getElementById('serviceModalIntro').textContent = local(item.intro);
    document.getElementById('serviceModalNote').textContent = local(item.note);
    const list = document.getElementById('serviceModalFeatures');
    list.replaceChildren();
    item.features.forEach(function (feature) {
      const li = document.createElement('li');
      const icon = document.createElement('i');
      icon.className = 'bi bi-check-circle-fill';
      icon.setAttribute('aria-hidden', 'true');
      const span = document.createElement('span');
      span.textContent = local(feature);
      li.append(icon, span);
      list.appendChild(li);
    });
    modal.show();
  }

  document.addEventListener('click', function (event) {
    const detailTrigger = event.target.closest('[data-service-open]');
    if (detailTrigger) {
      showDetails(detailTrigger.getAttribute('data-service-open'));
      return;
    }
    const serviceLink = event.target.closest('[data-service-go]');
    if (serviceLink) {
      event.preventDefault();
      openService(serviceLink.getAttribute('data-service-go'));
    }
  });

  document.getElementById('serviceModalContinue').addEventListener('click', function () {
    if (selectedKey) openService(selectedKey);
  });
})();
