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
    document.getElementById('serviceModalTitle').textContent = item.title;
    document.getElementById('serviceModalIcon').innerHTML = '<i class="bi ' + item.icon + '" aria-hidden="true"></i>';
    document.getElementById('serviceModalIntro').textContent = item.intro;
    document.getElementById('serviceModalNote').textContent = item.note;
    const list = document.getElementById('serviceModalFeatures');
    list.replaceChildren();
    item.features.forEach(function (feature) {
      const li = document.createElement('li');
      const icon = document.createElement('i');
      icon.className = 'bi bi-check-circle-fill';
      icon.setAttribute('aria-hidden', 'true');
      const span = document.createElement('span');
      span.textContent = feature;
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
