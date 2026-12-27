{
  // Texte wie im Programm
  const text = document.documentElement.lang === 'de' ? {
    devices: ['Kopfhörer', 'Lautsprecher', 'Monitor'], colors: ['Automatisch', 'Schwarz', 'Rot', 'Gelb', 'Blau', 'Pink'],
    turnOn: 'Headset einschalten', turnOff: 'Headset ausschalten', on: 'Headset an', battery: 'Akku', off: 'Headset aus oder in der Station',
    noSwitch: 'Nicht umschalten', calls: 'Anrufe', likeSound: 'Wie der Ton',
    switchCalls: 'Anrufe mit umschalten', autostart: 'Mit Windows starten', color: 'Akkufarbe', clock: '14:42<br>27.12.2026', percent: ' %',
  } : {
    devices: ['Headphones', 'Speakers', 'Monitor'], colors: ['Automatic', 'Black', 'Red', 'Yellow', 'Blue', 'Pink'],
    turnOn: 'Turn headset on', turnOff: 'Turn headset off', on: 'Headset on', battery: 'battery', off: 'Headset off or in its dock',
    noSwitch: 'Do not switch', calls: 'Calls', likeSound: 'Same as sound',
    switchCalls: 'Switch calls too', autostart: 'Start with Windows', color: 'Battery color', clock: '2:42 PM<br>12/27/2026', percent: '%',
  };
  const devices = text.devices;
  const colors = [null, '#1a1a1a', '#dc0000', '#f0b400', '#005adc', '#f01e96'];
  // sound und calls: Gerät für "an" und "aus", null = nicht umschalten bzw. wie der Ton
  const state = { on: false, level: 75, sound: [0, 1], calls: [null, null], switchCalls: false, autostart: true, color: 0, open: true, list: null };
  const headset = document.getElementById('headset'), level = document.getElementById('level'), percent = document.getElementById('percent');
  const chevron = '<svg width="12" height="12" viewBox="0 0 12 12" aria-hidden="true"><path d="M2 4l4 4 4-4" stroke="currentColor" stroke-width="1.5" fill="none"/></svg>';

  const pick = (kind, side) => `<button type="button" class="pick ${kind}" data-list="${kind} ${side}" aria-expanded="false"><span class="what"></span> <span class="name"></span>${chevron}</button>`;
  const toggle = (key, text) => `<button type="button" class="line" role="switch" data-toggle="${key}">${text}<i></i></button>`;
  const scenes = [...document.querySelectorAll('.scene')].map(root => {
    root.innerHTML = `
      <div class="fly">
        <div class="rows">
          <svg class="rail" width="48" height="132" aria-hidden="true">
            <path stroke="var(--ink)" stroke-width="5" fill="none"/>
            <circle cx="36" cy="32" r="9" fill="none" stroke="var(--ink)" stroke-width="5"/>
            <circle class="lower" cx="36" r="9" fill="none" stroke="var(--ink)" stroke-width="5"/>
            <circle class="ball" cx="36" cy="32" r="11.5" fill="var(--accent)"/>
          </svg>
          <div>${pick('sound', 0)}${pick('calls', 0)}</div>
          <div>${pick('sound', 1)}${pick('calls', 1)}</div>
          <div class="pop" hidden></div>
        </div>
        <div class="more">
          ${toggle('switchCalls', text.switchCalls)}${toggle('autostart', text.autostart)}
          <div class="line">${text.color}<div class="dots">${colors.map((color, i) => `<button type="button" data-color="${i}" aria-label="${text.colors[i]}" title="${text.colors[i]}"><span style="background:${color ?? 'linear-gradient(90deg,#fff 50%,#1a1a1a 50%)'}"></span></button>`).join('')}</div></div>
        </div>
      </div>
      <div class="bar"><span class="other"></span><span class="other"></span><span class="other"></span><button type="button" class="tray" data-tray><canvas></canvas></button><span class="clock">${text.clock}</span></div>`;
    return root;
  });

  // Dieselbe Zeichnung wie im Programm (TrayImage.cs): Zahl über einer Batterie, ohne Headset das Logo.
  const paint = (canvas, ink) => {
    const size = canvas.width = canvas.height = Math.round(16 * Math.max(1, devicePixelRatio)), scale = size / 16;
    const x = canvas.getContext('2d');
    x.fillStyle = x.strokeStyle = ink;
    if (!state.on) {
      x.scale(scale, scale);
      x.lineWidth = 1.8; x.beginPath(); x.moveTo(3.5, 9.5); x.bezierCurveTo(3.5, 1, 12.5, 1, 12.5, 9.5); x.stroke();
      x.lineWidth = 1.4;
      for (const center of [3.5, 12.5]) { x.beginPath(); x.arc(center, 11.5, 2.8, 0, 7); x.stroke(); if (center > 8) x.fill(); }
      return;
    }
    const full = state.level > 99;
    x.textAlign = 'center';
    x.font = `600 ${(full ? 10 : 11) * scale}px "Segoe UI", system-ui, sans-serif`;
    x.fillText(state.level, size / 2, (full ? 8.4 : 9) * scale, size);
    const line = Math.max(1, Math.floor(scale)), height = Math.round(6 * scale), width = size - line, top = size - height, third = Math.floor(height / 3);
    x.fillRect(0, top, width, line); x.fillRect(0, size - line, width, line);
    x.fillRect(0, top, line, height); x.fillRect(width - line, top, line, height);
    x.fillRect(width, top + third, line, height - 2 * third);
    const inner = width - 4 * line;
    x.fillRect(2 * line, top + 2 * line, state.level && Math.max(1, Math.round(inner * state.level / 100)), height - 4 * line);
  };

  const draw = () => {
    headset.textContent = state.on ? text.turnOff : text.turnOn;
    const battery = `${text.battery} ${state.level}${text.percent}`;
    percent.textContent = `${state.level}${text.percent}`;
    const distance = state.switchCalls ? 108 : 68;
    for (const root of scenes) {
      const get = selector => root.querySelector(selector), dark = root.classList.contains('dark');
      get('.fly').hidden = !state.open;
      get('.rail').setAttribute('height', distance + 64);
      get('.rail path').setAttribute('d', `M27 32C-3 32 -3 ${32 + distance} 27 ${32 + distance}`);
      get('.lower').setAttribute('cy', 32 + distance);
      get('.ball').style.transform = `translateY(${state.on ? 0 : distance}px)`;
      for (const button of root.querySelectorAll('[data-list]')) {
        const [kind, side] = button.dataset.list.split(' '), choice = state[kind][side], sound = kind === 'sound';
        button.hidden = !sound && !state.switchCalls;
        button.setAttribute('aria-expanded', state.list === button.dataset.list);
        button.children[0].textContent = !sound ? text.calls : side === '1' ? text.off : state.on ? `${text.on}, ${battery}` : text.on;
        button.children[1].textContent = devices[choice] ?? (sound ? text.noSwitch : text.likeSound);
      }
      const list = get('.pop');
      list.hidden = !state.list;
      if (state.list) {
        const [kind, side] = state.list.split(' '), owner = get(`[data-list="${state.list}"]`);
        list.style.top = `${owner.offsetTop + owner.offsetHeight + 2}px`;
        list.innerHTML = [...devices.keys(), null].map(i => `<button type="button" data-choose="${i}" aria-pressed="${state[kind][side] === i}">${devices[i] ?? (kind === 'sound' ? text.noSwitch : text.likeSound)}</button>`).join('');
      }
      for (const button of root.querySelectorAll('[data-toggle]')) button.setAttribute('aria-checked', state[button.dataset.toggle]);
      for (const button of root.querySelectorAll('[data-color]')) button.setAttribute('aria-pressed', +button.dataset.color === state.color);
      const tray = get('.tray'), title = `Hopp: ${state.on ? battery : text.off}`;
      tray.title = title; tray.setAttribute('aria-label', title); tray.setAttribute('aria-expanded', state.open);
      const automatic = dark ? '#fff' : '#1a1a1a';
      paint(tray.firstChild, !state.on ? automatic : state.level <= 20 ? (dark ? '#ff6e6e' : '#c40000') : colors[state.color] ?? automatic);
    }
  };

  // Das Headset geht einmal von selbst an, damit man den Sprung sieht.
  const intro = setTimeout(() => { state.on = true; draw(); }, matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 1100);
  const closeList = scene => {
    const owner = state.list;
    state.list = null; draw();
    scene?.querySelector(`[data-list="${owner}"]`).focus();
  };
  document.addEventListener('click', event => {
    const button = event.target.closest('button'), scene = event.target.closest('.scene'), data = button?.dataset ?? {};
    if (button) clearTimeout(intro);
    if (data.choose) {
      const [kind, side] = state.list.split(' ');
      state[kind][side] = JSON.parse(data.choose);
      return closeList(scene);
    }
    const list = data.list && data.list !== state.list ? data.list : null;
    if (button === headset) state.on = !state.on;
    else if ('tray' in data) state.open = !state.open;
    else if (data.toggle) state[data.toggle] = !state[data.toggle];
    else if (data.color) state.color = +data.color;
    else if (!data.list && !state.list) return;
    state.list = list; draw();
    if (list) scene.querySelector('.pop [aria-pressed=true]').focus({ preventScroll: true });
  });
  document.addEventListener('keydown', event => {
    const scene = event.target.closest?.('.scene');
    if (event.key !== 'Escape' || !scene) return;
    if (state.list) return closeList(scene);
    state.open = false; draw();
    scene.querySelector('.tray').focus();
  });
  level.addEventListener('input', () => { clearTimeout(intro); state.level = +level.value; state.on = true; draw(); });
  matchMedia(`(resolution: ${devicePixelRatio}dppx)`).addEventListener('change', draw);
  draw();
}
