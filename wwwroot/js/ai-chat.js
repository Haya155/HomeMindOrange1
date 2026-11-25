(function () {
  if (sessionStorage.getItem('homemindDemoAuthenticated') !== 'true') {
    window.location.replace('/login?returnUrl=' + encodeURIComponent('/ai-assistant'));
    return;
  }
  const messagesEl = document.getElementById('chatMessages');
  const form = document.getElementById('chatForm');
  const input = document.getElementById('chatInput');
  const device = document.getElementById('chatDevice');
  const clear = document.getElementById('clearChat');
  const suggestions = document.getElementById('chatSuggestions');
  const sendButton = form ? form.querySelector('button[type="submit"]') : null;
  if (!messagesEl || !form || !input || !device || !clear || !suggestions || !sendButton) return;

  const chatContext = new URLSearchParams(location.search).get('context') || 'individual';
  const isTechnicianContext = chatContext === 'technician';
  const STORAGE_KEY = 'homemind-ai-chat-demo-' + chatContext;
  let history = [];
  const mascot = '<span class="hm-chat-bot" aria-hidden="true"><i></i><i></i></span>';

  function scrollBottom() { messagesEl.scrollTop = messagesEl.scrollHeight; }
  function deviceLabel() { return device.options[device.selectedIndex]?.textContent.trim() || device.value; }
  function addMessage(role, text, offerService) {
    const row = document.createElement('div'); row.className = 'chat-message ' + role;
    const avatar = document.createElement('div'); avatar.className = 'chat-avatar';
    avatar.innerHTML = role === 'assistant' ? mascot : '<i class="bi bi-person-fill"></i>';
    const bubble = document.createElement('div'); bubble.className = 'chat-bubble';
    const name = document.createElement('strong'); name.textContent = role === 'assistant' ? 'HOMEmind AI' : 'You';
    const paragraph = document.createElement('p'); paragraph.textContent = text;
    bubble.append(name, paragraph);
    if (role === 'assistant' && offerService && !isTechnicianContext) {
      const action = document.createElement('a');
      action.className = 'chat-service-action';
      action.innerHTML = '<i class="bi bi-tools" aria-hidden="true"></i> Request a technician';
      const url = new URL('/live-dispatch', window.location.href);
      url.searchParams.set('deviceId', device.value);
      url.searchParams.set('issue', userHistory().slice(-3).join(' | '));
      action.href = url.toString();
      bubble.appendChild(action);
    }
    row.append(avatar, bubble); messagesEl.appendChild(row); scrollBottom();
  }
  function persist() {
    try { sessionStorage.setItem(STORAGE_KEY, JSON.stringify({ history, device: device.value })); } catch (_) {}
  }
  function load() {
    try {
      const saved = JSON.parse(sessionStorage.getItem(STORAGE_KEY) || 'null');
      if (saved && Array.isArray(saved.history) && saved.history.length) {
        history = saved.history;
        if (saved.device && Array.from(device.options).some(option => option.value === saved.device)) device.value = saved.device;
        messagesEl.replaceChildren();
        history.forEach(m => addMessage(m.role, m.text, !!m.offerService));
        suggestions.hidden = true;
      }
    } catch (_) { sessionStorage.removeItem(STORAGE_KEY); }
  }
  function userHistory() { return history.filter(item => item.role === 'user').map(item => item.text); }
  function hasDanger(text) { return /smoke|burning smell|sparks?|electric shock|gas smell|fire|flood|water near (the )?(plug|socket|wire)|exposed wire/i.test(text); }
  function issueKind(text) {
    const t = text.toLowerCase();
    const selectedDevice = deviceLabel().toLowerCase();
    if (/refrigerator|fridge|freezer/.test(selectedDevice) && /not cool|not cooling|not cold|food warm|freezer warm|temperature/.test(t)) return 'fridge-cooling';
    if (/air conditioner|ac|split unit/.test(selectedDevice) && /not cool|not cooling|warm air|hot air|cooling problem|temperature/.test(t)) return 'ac-cooling';
    if (/not cool|not cooling|warm air|hot air|cooling problem|air conditioner.*(warm|hot)/.test(t)) return 'ac-cooling';
    if (/leak|drip|water coming out|water under|water around/.test(t)) return 'leak';
    if (/not turn on|won't turn on|doesn't turn on|no power|not start|won't start/.test(t)) return 'power';
    if (/noise|noisy|buzz|rattle|grinding|vibrat|shak/.test(t)) return 'noise';
    if (/not drain|doesn't drain|won't drain|water stays|water left inside/.test(t)) return 'drain';
    if (/not cold|food warm|freezer warm|fridge.*warm|refrigerator.*warm/.test(t)) return 'fridge-cooling';
    if (/low pressure|no water|no flow|weak flow|pump/.test(t)) return 'water-flow';
    if (/not heat|not heating|no hot water|water is cold/.test(t)) return 'heating';
    if (/error|code|flashing|warning light/.test(t)) return 'error';
    return 'unknown';
  }
  function safeAdvice(kind, currentDevice) {
    const d = currentDevice.toLowerCase();
    if (kind === 'ac-cooling') return 'You can safely check the thermostat is set to Cool, the temperature is lower than the room, and the air filter is not visibly blocked. Switch the unit off before cleaning an accessible filter. If it still does not cool, request a technician.';
    if (kind === 'leak') return 'Stop using the device until the source is clear. If water is near a socket or electrical part, switch off power only if you can do so safely. Do not open the device. A technician should inspect the leak.';
    if (kind === 'power') return 'Check only that the plug is fully connected and the room breaker has not tripped. Do not open the casing or touch wiring. If the breaker trips again, leave the device off and request a technician.';
    if (kind === 'noise') return 'Stop the device if the noise is loud, grinding, or accompanied by strong vibration. Check that it is level and that nothing is touching the outside. Do not remove covers.';
    if (kind === 'drain') return 'Turn the machine off. Check the user-accessible drain filter only if the manual allows it and the water has cooled. Do not open internal panels. If it remains blocked, request a technician.';
    if (kind === 'fridge-cooling') return 'Check that the door closes fully and that food is not blocking the air vents. Keep the door closed as much as possible. If the temperature does not recover, arrange a technician inspection.';
    if (kind === 'water-flow') return 'Check that the water supply valve is open and that there is no visible external leak. Do not open the pump or touch electrical parts. Persistent low pressure needs a technician inspection.';
    if (kind === 'heating') return 'Check the temperature setting and the power indicator only. Do not open a boiler or water heater, especially if it uses gas or high-voltage power. Request a qualified technician if it does not heat.';
    if (kind === 'error') return 'Please share the exact error code or describe which light is flashing. Avoid resetting the device repeatedly; the code can help the technician identify the issue.';
    return 'Tell me what you noticed first: does the device fail to start, work differently than usual, make a sound, leak, or show a warning?';
  }
  function demoReply(message) {
    const latest = message.trim();
    const past = userHistory();
    const firstProblem = past.length ? past[0] : latest;
    if (hasDanger(latest)) return 'Please stop using the device now. Keep away from smoke, exposed wires, gas, or water near electricity. If safe, switch off the power at the main switch and contact a qualified technician. If anyone is in immediate danger, contact emergency services.';

    const kind = issueKind(firstProblem + ' ' + latest);
    const turn = past.length;
    const d = deviceLabel().toLowerCase();
    const t = latest.toLowerCase();

    if (turn <= 1) {
      if (kind === 'ac-cooling') return 'Is the air conditioner running but blowing warm air, or is it not turning on at all?';
      if (kind === 'leak') return 'Where is the water coming from: underneath the device, from a hose or pipe, or from inside the unit?';
      if (kind === 'power') return 'When you try to turn it on, do any lights or sounds appear, or is there no response at all?';
      if (kind === 'noise') return 'When do you hear the noise: while starting, during normal operation, or near the end of the cycle?';
      if (kind === 'drain') return 'Does water remain inside after the cycle, or does the machine stop before the drain stage?';
      if (kind === 'fridge-cooling') return 'Is the freezer also warm, or is only the refrigerator section not cooling?';
      if (kind === 'water-flow') return 'Is there no water flow at all, or is the pressure weaker than usual?';
      if (kind === 'heating') return 'Is the water completely cold, or does it become warm but not hot enough?';
      if (kind === 'error') return 'What is the exact error code, or which indicator light is flashing?';
    }

    if (turn === 2) {
      if (kind === 'ac-cooling') return 'Thanks. Does the outdoor unit start, and is the airflow from the indoor unit strong or weak?';
      if (kind === 'leak') return 'Does the leak happen only while the device is running, or does it continue even when the device is off?';
      if (kind === 'power') return 'Did the device stop suddenly, or has it been difficult to start for a while? Does the breaker stay on?';
      if (kind === 'noise') return 'Does the device still complete its cycle, or does it stop when the noise begins?';
      if (kind === 'drain') return 'Is the drain hose kinked or visibly blocked from the outside? Do not disconnect it while the machine contains hot water.';
      if (kind === 'fridge-cooling') return 'Have you noticed the compressor running continuously, or does it keep switching on and off?';
      if (kind === 'water-flow') return 'Did the pressure change suddenly, and do other taps or outlets have the same problem?';
      if (kind === 'heating') return 'Does the heater show a normal power or status light, or is there an error indicator?';
      if (kind === 'error') return 'When does the code appear: immediately after switching on, or only after the device starts working?';
    }

    if (turn === 1 && kind === 'unknown') return 'When did you first notice this: today, over the last few days, or has it been happening for longer?';
    if (turn === 2 && kind === 'unknown') return 'Does it happen every time you use the device, or only sometimes? Have you noticed an unusual sound, smell, leak, or warning light?';
    if (turn >= 3) {
      const advice = kind === 'unknown'
        ? 'I do not have enough information to identify a likely cause safely. Avoid opening the device or touching internal parts. A technician can inspect it and confirm the fault.'
        : safeAdvice(kind, d);
      return advice + '\n\nIf the problem continues, a technician can inspect the device.';
    }

    if (d.includes('air conditioner')) return 'Is the issue cooling, airflow, unusual noise, water leakage, or turning on?';
    if (d.includes('washing machine')) return 'Is the issue filling, washing, spinning, draining, or unusual vibration?';
    if (d.includes('refrigerator')) return 'Is it not cooling, making noise, leaking water, or showing a warning light?';
    if (d.includes('water pump')) return 'Is there no water flow, low pressure, unusual noise, or a visible leak?';
    if (d.includes('water heater')) return 'Is the water not heating, is there a leak, or do you see a warning light?';
    return 'What happens just before the problem starts? Tell me about any sound, smell, warning light, or error code.';
  }

  async function getReply(message) {
    if (window.HOMEMIND_AI_ENDPOINT) {
      const response = await fetch(window.HOMEMIND_AI_ENDPOINT, {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ device: deviceLabel(), deviceId: device.value, message, history, context: chatContext })
      });
      if (!response.ok) throw new Error('AI request failed');
      const data = await response.json();
      if (!data.reply) throw new Error('No reply returned');
      return data.reply;
    }
    return demoReply(message);
  }

  const requestedDeviceId = new URLSearchParams(location.search).get('deviceId');
  const deviceIdMap = {
    'samsung-ac-living': 'samsung-active-cat-ac-living',
    'samsung-tv-living': 'samsung-active-cat-smart-tvliving',
    'lg-ac-bedroom': 'lg-active-cat-ac-bedroom',
    'lg-tv-bedroom': 'lg-active-cat-smart-tvbedroom',
    'lg-refrigerator-kitchen': 'lg-active-cat-appl-fridge',
    'samsung-dishwasher-kitchen': 'samsung-active-cat-appl-dishwasher',
    'lg-oven-kitchen': 'lg-active-cat-appl-oven',
    'samsung-microwave-kitchen': 'samsung-expired-cat-appl-microwave',
    'samsung-washer-laundry': 'samsung-active-cat-wash-washer',
    'lg-dryer-laundry': 'lg-active-cat-appl-dryer',
    'ariston-water-heater-bathroom': 'ariston-expired-cat-elec-heater',
    'samsung-freezer-store': 'samsung-active-cat-appl-freezer',
    'ariston-boiler-utility': 'ariston-active-cat-elec-boiler',
    'grundfos-water-pump-roof': 'grundfos-expired-cat-water-pump'
  };
  if (isTechnicianContext) {
    device.innerHTML = [
      ['technician-ac', 'Air Conditioner'],
      ['technician-washer', 'Washing Machine'],
      ['technician-fridge', 'Refrigerator'],
      ['technician-heater', 'Water Heater'],
      ['technician-pump', 'Water Pump'],
      ['technician-other', 'Other Equipment']
    ].map(item => '<option value="' + item[0] + '">' + item[1] + '</option>').join('');
    const welcome = messagesEl.querySelector('.chat-message.assistant .chat-bubble p');
    if (welcome) welcome.textContent = 'Hi! Tell me about the equipment issue you are handling. I can help you narrow down possible causes and diagnostic checks.';
    const deviceLabelElement = document.querySelector('label[for="chatDevice"]');
    if (deviceLabelElement) deviceLabelElement.textContent = 'Equipment';
    input.placeholder = 'Describe the issue or ask a technical question...';
  }
  load();
  const resolvedDeviceId = deviceIdMap[requestedDeviceId] || requestedDeviceId;
  if (resolvedDeviceId && Array.from(device.options).some(option => option.value === resolvedDeviceId)) device.value = resolvedDeviceId;
  suggestions.addEventListener('click', function (event) {
    const chip = event.target.closest('button');
    if (chip) { input.value = chip.textContent.trim(); input.focus(); }
  });
  device.addEventListener('change', persist);
  input.addEventListener('keydown', function (event) {
    if (event.key === 'Enter' && !event.shiftKey) { event.preventDefault(); form.requestSubmit(); }
  });
  form.addEventListener('submit', async function (event) {
    event.preventDefault();
    const message = input.value.trim();
    if (!message || sendButton.disabled) return;
    addMessage('user', message);
    history.push({ role: 'user', text: message });
    input.value = '';
    suggestions.hidden = true;
    persist();
    sendButton.disabled = true;
    input.disabled = true;
    const typing = document.createElement('div');
    typing.className = 'chat-message assistant';
    typing.innerHTML = '<div class="chat-avatar">' + mascot + '</div><div class="chat-bubble"><strong>HOMEmind AI</strong><p class="typing-dots">Thinking…</p></div>';
    messagesEl.appendChild(typing); scrollBottom();
    let reply;
    try { reply = await getReply(message); }
    catch (_) { reply = 'I could not connect right now. Please try again, or send a service request if the problem needs attention.'; }
    typing.remove();
    const offerService = /technician|professional inspection|inspect the device|request service/i.test(reply);
    addMessage('assistant', reply, offerService);
    history.push({ role: 'assistant', text: reply, offerService });
    persist();
    sendButton.disabled = false;
    input.disabled = false;
    input.focus();
  });
  clear.addEventListener('click', function () {
    history = [];
    messagesEl.replaceChildren();
    sessionStorage.removeItem(STORAGE_KEY);
    suggestions.hidden = false;
    addMessage('assistant', 'Hi! I’m your HOMEmind assistant. Tell me what is happening with your device, and I’ll help you check it step by step.');
    input.value = '';
  });
})();
