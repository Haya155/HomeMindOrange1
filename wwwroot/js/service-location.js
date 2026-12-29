(() => {
 const el = id => document.getElementById(id);
 const lat = el('serviceLatitude'), lng = el('serviceLongitude'), address = el('location'), status = el('locationStatus'), panel = el('serviceMap');
 if (!lat || !lng || !address) return;
 let map, marker, lookupTimer, lookupController, suggestedAddress = '';
 const placeCache = new Map();
 const ar = document.documentElement.lang.toLowerCase().startsWith('ar');
 async function resolveArea(a,b) {
   const key = a.toFixed(4)+','+b.toFixed(4);
   const version = key;
   if (lookupController) lookupController.abort();
   lookupController = new AbortController();
   try {
     let place = placeCache.get(key);
     if (!place) {
       const endpoint = panel.dataset.reverseEndpoint || 'https://photon.komoot.io/reverse';
       const url = new URL(endpoint, location.href);
       url.searchParams.set('lat', String(a)); url.searchParams.set('lon', String(b));
       url.searchParams.set('lang', ar ? 'ar' : 'en'); url.searchParams.set('limit','1');
       const response = await fetch(url, {signal:lookupController.signal});
       if (!response.ok) throw Error('Reverse geocoding failed');
       const p = (await response.json()).features?.[0]?.properties;
       place = p && [...new Set([p.name, p.street, p.district, p.city, p.state].filter(Boolean))].join(', ');
       if (place) placeCache.set(key, place);
     }
     if (version !== Number(lat.value).toFixed(4)+','+Number(lng.value).toFixed(4)) return;
     if (place && (!address.value.trim() || address.value === suggestedAddress)) {
       address.value = place.slice(0,250); suggestedAddress = address.value;
       status.textContent = ar ? 'تم تحديد المنطقة. أضف الشارع ورقم المبنى أو العلامة القريبة لتأكيد العنوان.' : 'Area found. Add the street, building and landmark to confirm the address.';
     } else if (!place) status.textContent = ar ? 'لم نجد اسم المنطقة. أدخل العنوان التفصيلي يدويًا.' : 'Area name unavailable. Enter the detailed address manually.';
   } catch (error) {
     if (error.name !== 'AbortError') status.textContent = ar ? 'تعذر جلب اسم المنطقة. أدخل العنوان التفصيلي يدويًا.' : 'Area lookup unavailable. Enter the detailed address manually.';
   }
 }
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
   // Keep the coordinates in the hidden fields for directions. A pin is not a street address.
   if (/^\s*-?\d+\.\d+\s*,\s*-?\d+\.\d+\s*$/.test(address.value)) address.value = '';
   status.textContent = 'Pin selected. Enter the area, street and building in the address field.';
   clearTimeout(lookupTimer);
   lookupTimer = setTimeout(() => resolveArea(a,b), 850);
   if (showMap()) {
     if (!marker) { marker = L.marker([a,b],{draggable:true}).addTo(map); marker.on('dragend', () => {const p=marker.getLatLng();setPin(p.lat,p.lng);}); }
     else marker.setLatLng([a,b]);
     map.setView([a,b], Math.max(map.getZoom(),15));
   } else status.textContent = 'Pin saved. Enter the area, street and building.';
 }
 el('pickMap').addEventListener('click', () => { if(showMap()) status.textContent='Click the map to select your service location.'; });
 el('useGps').addEventListener('click', () => {
   if (!navigator.geolocation) {status.textContent='Location unavailable. Enter an address manually.';return;}
   status.textContent='Getting your location…';
   navigator.geolocation.getCurrentPosition(p=>setPin(p.coords.latitude,p.coords.longitude),()=>{status.textContent='Could not get your location. Choose on map or enter your address.';},{enableHighAccuracy:false,timeout:25000,maximumAge:60000});
 });
 el('clearPin').addEventListener('click',()=>{clearTimeout(lookupTimer);lookupController?.abort();lat.value='';lng.value='';if(marker){marker.remove();marker=null;}status.textContent='Pin cleared. Your typed address will be used.';});
 if(lat.value && lng.value && Number.isFinite(Number(lat.value)) && Number.isFinite(Number(lng.value))) {
   // Restored form values are not a new user selection; never overwrite a saved address.
   if(showMap()) { marker = L.marker([Number(lat.value),Number(lng.value)],{draggable:true}).addTo(map); marker.on('dragend', () => {const p=marker.getLatLng();setPin(p.lat,p.lng);}); map.setView([Number(lat.value),Number(lng.value)],15); }
 }
})();
