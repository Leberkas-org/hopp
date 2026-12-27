// Kopiert die Projektseite, trägt Version und Download der neuesten Veröffentlichung ein und füllt das Impressum.
//   node .github/build-page.mjs <Zielordner>
import { cp, readFile, writeFile } from 'node:fs/promises';

const { GITHUB_API_URL: api, GITHUB_REPOSITORY: repository, GITHUB_TOKEN: token } = process.env;
const target = process.argv[2];

// Steht nicht im Repository, damit die Anschrift nicht dauerhaft in der Git-Historie landet.
const contact = {};
for (const key of ['NAME', 'ADDRESS', 'EMAIL']) {
  const value = process.env[`IMPRESSUM_${key}`]?.trim();
  if (!value) throw new Error(`IMPRESSUM_${key} fehlt. Ohne Impressum geht die Seite nicht online.`);
  contact[key] = value.replace(/[&<>"]/g, c => `&#${c.charCodeAt(0)};`);
}

const response = await fetch(`${api}/repos/${repository}/releases/latest`, {
  headers: { Accept: 'application/vnd.github+json', ...(token && { Authorization: `Bearer ${token}` }) },
});
// 404 heißt: noch keine Version, dann bleibt "kommt bald" stehen. Bei anderen Fehlern bleibt die alte Seite online.
if (!response.ok && response.status !== 404) throw new Error(`GitHub antwortet mit ${response.status}`);

let release;
if (response.ok) {
  const { tag_name: tag, assets } = await response.json();
  const setup = assets.find(asset => asset.name.endsWith('Setup.exe'));
  if (!setup) throw new Error(`${tag} hat kein Installationsprogramm`);
  if (!/^v[\d.]+$/.test(tag) || !/^[\w.-]+$/.test(setup.name)) throw new Error(`Unerwarteter Name: ${tag}, ${setup.name}`);
  // Der Link zeigt immer auf die neueste Version, auch wenn die Seite einmal nicht aktualisiert wurde.
  release = { VERSION: tag.slice(1), DOWNLOAD: `https://github.com/${repository}/releases/latest/download/${setup.name}` };
}

await cp('site', target, { recursive: true });
for (const file of ['index.html', 'en/index.html', 'impressum.html', 'en/imprint.html']) {
  let page = await readFile(`${target}/${file}`, 'utf8');
  if (file.endsWith('index.html')) {
    const parts = /<!--download-->(.*?)<!--release (.*?) \/download-->/s;
    if (!parts.test(page)) throw new Error(`${file}: Markierung für den Download fehlt`);
    page = page.replace(parts, release ? '$2' : '$1');
  }
  const values = { ...contact, ...release };
  page = page.replace(/\{\{(\w+)\}\}/g, (_, key) => {
    if (!(key in values)) throw new Error(`${file}: ${key} ist unbekannt`);
    return values[key];
  });
  await writeFile(`${target}/${file}`, page);
}
console.log(response.ok ? 'Seite mit Download gebaut' : 'Seite ohne Download gebaut, es gibt noch keine Version');
