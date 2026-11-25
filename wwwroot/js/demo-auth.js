// Front-end demo of the access gate. ASP.NET Core must enforce the same checks on the server.
// Technician and agent pages stay locked until the provider has an active trial or paid month.
(function () {
  var DAY = 24 * 60 * 60 * 1000;
  var PRICE = { technician: 20, 'service-center': 30 };
  var WARN_DAYS = 5;

  function currentRelativeUrl() {
    return window.location.pathname.split('/').pop() + window.location.search + window.location.hash;
  }

  function subscriptionState(role) {
    try {
      var sub = JSON.parse(localStorage.getItem('homemindDemoProviderSubscription_' + role) || 'null');
      if (!sub || !sub.endDate) return { name: 'none' };
      var end = new Date(sub.endDate + 'T23:59:59');
      if (sub.status === 'active' && end >= new Date()) {
        return { name: 'active', end: end, isTrial: !!sub.isTrial, left: Math.ceil((end - new Date()) / DAY) };
      }
      return { name: 'ended', end: end };
    } catch (e) { return { name: 'none' }; }
  }

  function showBanner(text) {
    document.addEventListener('DOMContentLoaded', function () {
      var main = document.querySelector('.main-content');
      if (!main) return;
      var box = document.createElement('div');
      box.className = 'sub-banner';
      box.setAttribute('role', 'status');
      box.innerHTML = '<i class="bi bi-clock-history"></i><span>' + text + '</span><a href="/provider-plans">Subscription</a>';
      main.insertBefore(box, main.firstChild);
    });
  }

  var page = window.location.pathname.split('/').pop().toLowerCase();
    var expectedRole = null; // the server ([Authorize]) handles access now

  if (expectedRole) {
    var authenticated = sessionStorage.getItem('homemindDemoAuthenticated') === 'true';
    var actualRole = sessionStorage.getItem('homemindDemoRole');
    if (!authenticated || actualRole !== expectedRole) {
      window.location.replace('/login?type=' + encodeURIComponent(expectedRole) + '&returnUrl=' + encodeURIComponent(currentRelativeUrl()));
      return;
    }
    var sub = subscriptionState(expectedRole);
    if (sub.name !== 'active') {
      var target = currentRelativeUrl();
      sessionStorage.setItem('homemindDemoPendingDestination', target);
      window.location.replace('/provider-plans?type=' + encodeURIComponent(expectedRole) + '&returnUrl=' + encodeURIComponent(target));
      return;
    }
    if (sub.left <= WARN_DAYS) {
      showBanner((sub.isTrial ? 'Your free trial ends in ' : 'Your subscription ends in ') + sub.left + ' day' + (sub.left === 1 ? '' : 's') +
        '. Then ' + PRICE[expectedRole] + ' JOD / month.');
    }
  }

  document.addEventListener('click', function (event) {
    var logout = event.target.closest('a.danger[href$="/home"], a.logout-link[href$="/home"]');
    if (logout) {
      sessionStorage.removeItem('homemindDemoAuthenticated');
      sessionStorage.removeItem('homemindDemoRole');
      sessionStorage.removeItem('homemindDemoPendingDestination');
    }
  });
})();
