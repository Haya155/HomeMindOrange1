// Subscription page (front-end demo). Real plans, payment and access checks belong in ASP.NET Core.
(function () {
  var PLANS = {
    technician: {
      price: 20, trialDays: 30, name: 'Technician plan', icon: 'bi-person-gear',
      home: '/technician-dashboard',
      features: ['Receive new service requests', 'Manage active jobs and history', 'Customers pay you directly']
    },
    'service-center': {
      price: 30, trialDays: 30, name: 'Authorized agent plan', icon: 'bi-patch-check',
      home: '/service-center-dashboard',
      features: ['Receive warranty requests for your brands', 'Assign jobs to your own technicians', 'Record every service report']
    }
  };

  var params = new URLSearchParams(window.location.search);
  var role = params.get('type') || sessionStorage.getItem('homemindDemoRole');
  if (!PLANS[role]) { window.location.replace('/login'); return; }
  

  var plan = PLANS[role];
  var subKey = 'homemindDemoProviderSubscription_' + role;
  var trialKey = 'homemindDemoTrialUsed_' + role;

  function safeDestination(value) {
    try {
      var target = new URL(value, window.location.href);
      var folder = new URL('.', window.location.href);
      if (target.origin !== window.location.origin || !target.pathname.startsWith(folder.pathname) || target.pathname.endsWith('/provider-plans')) return plan.home;
      return target.pathname.slice(folder.pathname.length) + target.search + target.hash;
    } catch (e) { return plan.home; }
  }
  var destination = safeDestination(params.get('returnUrl') || sessionStorage.getItem('homemindDemoPendingDestination') || plan.home);

  function read() { try { return JSON.parse(localStorage.getItem(subKey) || 'null'); } catch (e) { return null; } }
  function isActive(s) { return !!s && s.status === 'active' && new Date(s.endDate + 'T23:59:59') >= new Date(); }
  function fmt(d) { return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0'); }
  function endIn(days) { var d = new Date(); d.setDate(d.getDate() + days - 1); return fmt(d); }
  function daysLeft(s) { return Math.max(0, Math.ceil((new Date(s.endDate + 'T23:59:59') - new Date()) / 86400000)); }

  var el = function (id) { return document.getElementById(id); };
  el('ppRole').textContent = role === 'technician' ? 'Technician' : 'Authorized agent';
  el('ppIcon').className = 'bi ' + plan.icon;
  el('ppPrice').textContent = plan.price;
  el('ppFirstPay').textContent = plan.price + ' JOD';
  el('ppMonthly').textContent = plan.price + ' JOD';
  el('ppFeatures').innerHTML = plan.features.map(function (f) { return '<li><i class="bi bi-check-circle-fill"></i>' + f + '</li>'; }).join('');

  var button = el('ppButton'), status = el('ppStatus'), badge = el('ppBadge'), pay = el('ppPay');
  function say(text, kind) { status.hidden = false; status.className = 'pp-status ' + (kind || ''); status.textContent = text; }
  function openWorkspace() { sessionStorage.removeItem('homemindDemoPendingDestination'); window.location.replace(destination); }

  var current = read();
  if (isActive(current)) {
    el('ppTitle').textContent = 'Your subscription is active';
    badge.textContent = current.isTrial ? 'Free trial' : 'Active';
    say((current.isTrial ? 'Free trial ends on ' : 'Renews on ') + current.endDate + ' (' + daysLeft(current) + ' days left).', 'success');
    button.textContent = 'Open workspace';
    button.onclick = openWorkspace;
  } else if (localStorage.getItem(trialKey) !== 'true') {
    el('ppTitle').textContent = 'Start your 30 days free';
    button.textContent = 'Start 30-day free trial';
    button.onclick = function () {
      localStorage.setItem(trialKey, 'true');
      localStorage.setItem(subKey, JSON.stringify({ status: 'active', isTrial: true, amountJOD: plan.price, startDate: fmt(new Date()), endDate: endIn(plan.trialDays) }));
      openWorkspace();
    };
  } else {
    el('ppTitle').textContent = 'Subscribe to continue';
    badge.textContent = 'Subscription required'; badge.className = 'pp-badge warn';
    el('ppPriceNote').textContent = 'per month';
    say(current ? 'Your subscription ended on ' + current.endDate + '. Subscribe to open your workspace.' : 'Subscribe to open your workspace.', 'warning');
    pay.hidden = false;
    button.textContent = 'Pay ' + plan.price + ' JOD and continue';
    button.onclick = function () {
      localStorage.setItem(subKey, JSON.stringify({ status: 'active', isTrial: false, amountJOD: plan.price, startDate: fmt(new Date()), endDate: endIn(30) }));
      openWorkspace();
    };
  }

  el('providerSignOut').addEventListener('click', function () {
    sessionStorage.removeItem('homemindDemoAuthenticated');
    sessionStorage.removeItem('homemindDemoRole');
    sessionStorage.removeItem('homemindDemoPendingDestination');
  });
})();
