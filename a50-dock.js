// Erkennt, ob das Astro A50 (Gen 5) in der Ladestation liegt.
// Den Status liest a50-status.ps1 direkt von der Ladestation, G HUB wird nicht gebraucht.
// Windows-Standardausgabegerät: draußen AUDIO_OUT, in der Station AUDIO_DOCK.
// Solange das Headset draußen ist, zeigt a50-tray.ps1 den Akkustand links in der Taskleiste an.
//
//   node a50-dock.js          dauerhaft überwachen
//   node a50-dock.js --once   einmal abfragen, ohne umzuschalten (Exit-Code 0 = Station, 1 = nicht, 2 = unbekannt)
//   node a50-dock.js --stop   laufende Überwachung beenden

const { execFile, spawn } = require('node:child_process');
const fs = require('node:fs');
const net = require('node:net');
const path = require('node:path');
const readline = require('node:readline');

const AUDIO_OUT = 'A50 Voice';
const AUDIO_DOCK = 'Realtek USB Audio';
const PIPE = '\\\\.\\pipe\\a50-dock';
const LOG_FILE = path.join(__dirname, 'a50-dock.log');
const LOG_MAX_BYTES = 500_000;
const AUDIO_RETRIES = 5;
const AUDIO_RETRY_MS = 10_000;
const RECONNECT_TASK = 'A50 Station neu verbinden'; // angelegt von install-reconnect.ps1
const RECONNECT_MAX = 3;
const RECONNECT_WAIT_MS = 30_000;
const once = process.argv.includes('--once');

const TEXT = {
  dock: 'IN DER LADESTATION',
  out: 'NICHT in der Ladestation',
  unknown: 'UNBEKANNT',
};
const EXIT = { dock: 0, out: 1, unknown: 2 };

let lastLine = '';
let lastDocked = null;
let reconnects = 0;
let lastReconnect = 0;
let tray = null;
let trayValue = 'hide';

function log(text) {
  const line = `[${new Date().toLocaleString('de-DE')}] ${text}`;
  console.log(line);
  if (once) return;
  try {
    // Im Hintergrund gibt es kein Fenster, deshalb zusätzlich in eine Datei schreiben.
    if (fs.existsSync(LOG_FILE) && fs.statSync(LOG_FILE).size > LOG_MAX_BYTES) fs.rmSync(LOG_FILE);
    fs.appendFileSync(LOG_FILE, line + '\n');
  } catch {} // Ein gesperrtes Protokoll darf die Überwachung nicht beenden.
}

function switchAudio(docked, retries = AUDIO_RETRIES) {
  const name = docked ? AUDIO_DOCK : AUDIO_OUT;
  const script = path.join(__dirname, 'set-audio.ps1');
  const args = ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', script, '-Name', name];
  execFile('powershell.exe', args, { windowsHide: true, timeout: 20000 }, (err, stdout, stderr) => {
    if (!err) return log(`Tonausgabe: ${stdout.trim()}`);
    log(`Tonausgabe konnte nicht umgeschaltet werden: ${(stdout || stderr || err.message).trim()}`);
    // Kurz nach dem Windows-Start fehlt das Audiogerät eventuell noch.
    if (retries > 0) {
      setTimeout(() => {
        if (lastDocked === docked) switchAudio(docked, retries - 1);
      }, AUDIO_RETRY_MS);
    }
  });
}

function startTray() {
  const script = path.join(__dirname, 'a50-tray.ps1');
  const args = ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', script];
  tray = spawn('powershell.exe', args, { windowsHide: true, stdio: ['pipe', 'ignore', 'pipe'] });

  let lastError = '';
  tray.stderr.on('data', (data) => (lastError = (lastError + data).slice(-500)));
  tray.on('error', (err) => (lastError = err.message));
  tray.stdin.on('error', () => {}); // close folgt
  tray.on('close', () => {
    log(`Akkuanzeige beendet, neuer Versuch. ${lastError.trim()}`.trim());
    setTimeout(startTray, 10_000);
  });
  tray.stdin.write(trayValue + '\n');
}

function setTray(value) {
  if (value === trayValue) return;
  trayValue = value;
  if (tray?.stdin.writable) tray.stdin.write(value + '\n');
}

function report(state, detail) {
  // Nur bei Zustandswechsel oder neuem Detail (z. B. Akkustand) ausgeben.
  const line = `${TEXT[state]} (${detail})`;
  if (line !== lastLine) {
    lastLine = line;
    log(line);
  }
  if (once) process.exit(EXIT[state]);
  if (state === 'unknown') setTray('hide');
}

function evaluate(percent, docked) {
  report(docked ? 'dock' : 'out', `Akku ${percent} %`);
  setTray(docked ? 'hide' : String(percent));

  // Nur beim Wechsel (und beim Start) umschalten, damit eine spätere Auswahl von Hand bestehen bleibt.
  if (!once && docked !== lastDocked) switchAudio(docked);
  lastDocked = docked;
}

function reconnectStation() {
  // Nach einem PC-Neustart bleibt die Station manchmal stumm, bis sie neu verbunden wird.
  if (once || reconnects >= RECONNECT_MAX || Date.now() - lastReconnect < RECONNECT_WAIT_MS) return;
  reconnects += 1;
  lastReconnect = Date.now();
  log(`Station wird neu verbunden (Versuch ${reconnects} von ${RECONNECT_MAX})`);
  execFile('schtasks.exe', ['/run', '/tn', RECONNECT_TASK], { windowsHide: true }, (err) => {
    if (err) log('Neu verbinden nicht möglich, ist die Aufgabe eingerichtet?');
  });
}

function connect() {
  const script = path.join(__dirname, 'a50-status.ps1');
  const args = ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', script, '-ParentId', String(process.pid)];
  const reader = spawn('powershell.exe', args, { windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'] });

  let lastError = '';
  reader.stderr.on('data', (data) => (lastError = (lastError + data).slice(-500)));
  reader.on('error', (err) => (lastError = err.message));

  readline.createInterface({ input: reader.stdout }).on('line', (line) => {
    const [status, percent, docked] = line.trim().split(' ');
    if (status === 'OK') {
      reconnects = 0;
      evaluate(Number(percent), docked === '1');
    } else if (status === 'KEINE_ANTWORT') {
      report('unknown', 'Station antwortet nicht');
      reconnectStation();
    } else if (status === 'KEIN_GERAET') report('unknown', 'Ladestation nicht gefunden');
  });

  reader.on('close', () => {
    report('unknown', `Statusabfrage beendet, neuer Versuch. ${lastError.trim()}`.trim());
    setTimeout(connect, 3000);
  });
}

if (process.argv.includes('--stop')) {
  const socket = net.connect(PIPE, () => socket.end('stop'));
  socket.on('error', () => console.log('Die A50-Überwachung läuft nicht.'));
  socket.on('close', (failed) => failed || console.log('Die A50-Überwachung wurde beendet.'));
  socket.resume();
} else if (once) {
  connect();
} else {
  // Die benannte Pipe dient als Sperre, damit das Programm nur einmal läuft.
  const lock = net.createServer((socket) => {
    socket.on('error', () => {});
    socket.on('data', (data) => {
      if (data.toString() !== 'stop') return socket.destroy();
      log('A50-Überwachung beendet');
      process.exit(0);
    });
  });
  lock.on('error', () => {
    console.log('Die A50-Überwachung läuft bereits.');
    process.exit(0);
  });
  lock.listen(PIPE, () => {
    log('A50-Überwachung gestartet');
    startTray();
    connect();
  });
}
