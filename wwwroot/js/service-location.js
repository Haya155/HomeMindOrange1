(() => {
 const el = id => document.getElementById(id);
 const lat = el('serviceLatitude'), lng = el('serviceLongitude'), address = el('location'), status = el('locationStatus'), panel = el('serviceMap');
 if (!lat || !lng || !address) return;
 let map, marker;
 function showMap() {
   if (!window.L) { status.textContent = 'Map unavailable. You can still enter your address.'; return false; }
   panel.hidden = false;
   if (!map) {
     map = L.map(panel).setView([31.95,35.91], 12);
     L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {maxZoom:19, attribution:'&copy; OpenStreetMap contributors'}).addTo(map);
     map.on('click', e => setPin(e.latlng.lat,e.latlng.lng));
   }
   requestAnimationFrame(() => map.invalidateSize()); setTimeout(() => map.invalidateSize(), 300); return true;
 }
 function setPin(a,b) {
   lat.value = a.toFixed(6); lng.value = b.toFixed(6);
   if (!address.value.trim()) address.value = a.toFixed(6) + ', ' + b.toFixed(6);
   status.textContent = 'Location selected. Enter or confirm the detailed address above.';
   if (showMap()) {
     if (!marker) { marker = L.marker([a,b],{draggable:true}).addTo(map); marker.on('dragend', () => {const p=marker.getLatLng();setPin(p.lat,p.lng);}); }
     else marker.setLatLng([a,b]);
     map.setView([a,b], Math.max(map.getZoom(),15));
   } else status.textContent = 'Coordinates saved. Enter your detailed address.';
 }
 el('pickMap').addEventListener('click', () => { if(showMap()) status.textContent='Click the map to select your service location.'; });
 el('useGps').addEventListener('click', () => {
   if (!navigator.geolocation) {status.textContent='Location unavailable. Enter an address manually.';return;}
   status.textContent='Getting your location…';
   navigator.geolocation.getCurrentPosition(p=>setPin(p.coords.latitude,p.coords.longitude),()=>{status.textContent='Could not get your location. Choose on map or enter your address.';},{enableHighAccuracy:false,timeout:25000,maximumAge:60000});
 });
 el('clearPin').addEventListener('click',()=>{lat.value='';lng.value='';if(marker){marker.remove();marker=null;}status.textContent='Pin cleared. Your typed address will be used.';});
 if(lat.value && lng.value) setPin(Number(lat.value),Number(lng.value));
})();
