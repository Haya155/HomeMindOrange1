(function () {
  const deviceId = new URLSearchParams(location.search).get('deviceId');
  if (!deviceId || deviceId === 'samsung-ac-living') return;

  const records = {
    'samsung-tv-living': { name:'Television', brand:'Samsung', model:'Not recorded', room:'Living Room', serial:'Not recorded', purchase:'Sep 1, 2026', warranty:'22 months remaining', end:'Sep 1, 2028', icon:'bi-tv', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'lg-ac-bedroom': { name:'Air Conditioner', brand:'LG', model:'Not recorded', room:'Master Bedroom', serial:'Not recorded', purchase:'Dec 10, 2025', warranty:'13 months remaining', end:'Dec 10, 2027', icon:'bi-snow', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'lg-tv-bedroom': { name:'Television', brand:'LG', model:'Not recorded', room:'Master Bedroom', serial:'Not recorded', purchase:'Jul 20, 2026', warranty:'9 months remaining', end:'Jul 20, 2027', icon:'bi-tv', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'lg-refrigerator-kitchen': { name:'Refrigerator', brand:'LG', model:'Not recorded', room:'Kitchen', serial:'Not recorded', purchase:'Nov 24, 2025', warranty:'23 days remaining', end:'Nov 24, 2026', icon:'bi-thermometer-snow', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'samsung-dishwasher-kitchen': { name:'Dishwasher', brand:'Samsung', model:'Not recorded', room:'Kitchen', serial:'Not recorded', purchase:'Jun 2, 2026', warranty:'19 months remaining', end:'Jun 2, 2028', icon:'bi-droplet-half', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'lg-oven-kitchen': { name:'Oven (Built-in)', brand:'LG', model:'Not recorded', room:'Kitchen', serial:'Not recorded', purchase:'Aug 12, 2025', warranty:'9 months remaining', end:'Aug 12, 2027', icon:'bi-fire', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'samsung-microwave-kitchen': { name:'Microwave', brand:'Samsung', model:'Not recorded', room:'Kitchen', serial:'Not recorded', purchase:'Feb 1, 2025', warranty:'Expired Feb 1, 2026', end:'Feb 1, 2026', icon:'bi-lightning-charge', status:'Warranty Expired', price:'Not recorded', plan:'Not set' },
    'samsung-washer-laundry': { name:'Washing Machine', brand:'Samsung', model:'Not recorded', room:'Laundry Room', serial:'Not recorded', purchase:'Mar 20, 2026', warranty:'17 months remaining', end:'Mar 20, 2028', icon:'bi-arrow-repeat', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'lg-dryer-laundry': { name:'Clothes Dryer', brand:'LG', model:'Not recorded', room:'Laundry Room', serial:'Not recorded', purchase:'Mar 20, 2026', warranty:'5 months remaining', end:'Mar 20, 2027', icon:'bi-wind', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'ariston-water-heater-bathroom': { name:'Water Heater', brand:'Ariston', model:'Not recorded', room:'Bathroom', serial:'Not recorded', purchase:'Sep 10, 2024', warranty:'Expired Sep 10, 2026', end:'Sep 10, 2026', icon:'bi-fire', status:'Warranty Expired', price:'Not recorded', plan:'Not set' },
    'samsung-freezer-store': { name:'Deep Freezer', brand:'Samsung', model:'Not recorded', room:'Store Room', serial:'Not recorded', purchase:'Mar 5, 2026', warranty:'16 months remaining', end:'Mar 5, 2028', icon:'bi-snow', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'ariston-boiler-utility': { name:'Heating Boiler', brand:'Ariston', model:'Not recorded', room:'Utility Room', serial:'Not recorded', purchase:'Oct 5, 2025', warranty:'11 months remaining', end:'Oct 5, 2027', icon:'bi-thermometer-half', status:'Warranty Active', price:'Not recorded', plan:'Not set' },
    'grundfos-water-pump-roof': { name:'Water Pump', brand:'Grundfos', model:'Not recorded', room:'Roof Water Tank', serial:'Not recorded', purchase:'Jan 8, 2024', warranty:'Expired Jan 8, 2026', end:'Jan 8, 2026', icon:'bi-water', status:'Warranty Expired', price:'Not recorded', plan:'Not set' }
  };
  const data = records[deviceId];
  if (!data) return;

  document.title = data.name + ' | HOMEmind';
  const heading = document.querySelector('.page-header h1');
  if (heading) heading.textContent = data.name;
  const badge = document.querySelector('.page-header .device-status');
  if (badge) {
    badge.lastChild.textContent = ' ' + data.status;
    badge.classList.toggle('expired', data.status.includes('Expired'));
  }
  const image = document.querySelector('.device-overview .device-image');
  if (image) {
    const icon = image.querySelector('i');
    if (icon) icon.className = 'bi ' + data.icon;
    const label = image.querySelector('span');
    if (label) label.textContent = data.name;
  }
  const topValues = document.querySelectorAll('.device-main-info .info-top h2');
  if (topValues[0]) topValues[0].textContent = data.brand;
  if (topValues[1]) topValues[1].textContent = data.model;
  const infoValues = document.querySelectorAll('.device-main-info .info-grid .info-item strong');
  [data.room, data.serial, data.purchase, data.warranty, data.price, data.plan].forEach((value, index) => {
    if (infoValues[index]) infoValues[index].textContent = value;
  });
  const serviceAction = document.querySelector('.action-card[href="/live-dispatch"]');
  if (serviceAction) serviceAction.href = '/live-dispatch?deviceId=' + encodeURIComponent(deviceId);
  const aiAction = document.querySelector('.action-card[href="/ai-assistant"]');
  if (aiAction) aiAction.href = '/ai-assistant?deviceId=' + encodeURIComponent(deviceId);
  const warrantyAction = document.querySelector('.action-card[href="/management/warranty"]');
  if (warrantyAction) warrantyAction.href = '/management/warranty#' + encodeURIComponent(deviceId);
})();
