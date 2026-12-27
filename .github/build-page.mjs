// Copies the project page, fills in version and download of the latest release and the contact details.
//   node .github/build-page.mjs <target folder>
import { cp, readFile, writeFile } from 'node:fs/promises';

const { GITHUB_API_URL: api, GITHUB_REPOSITORY: repository, GITHUB_TOKEN: token } = process.env;
const target = process.argv[2];

// Not in the repository, so that the address does not stay in the Git history for good.
const contact = {};
for (const key of ['NAME', 'ADDRESS', 'EMAIL']) {
  const value = process.env[`IMPRESSUM_${key}`]?.trim();
  if (!value) throw new Error(`IMPRESSUM_${key} is missing. The page does not go online without contact details.`);
  contact[key] = value.replace(/[&<>"]/g, c => `&#${c.charCodeAt(0)};`);
}

const response = await fetch(`${api}/repos/${repository}/releases/latest`, {
  headers: { Accept: 'application/vnd.github+json', ...(token && { Authorization: `Bearer ${token}` }) },
});
// 404 means: no release yet, "coming soon" stays. On other errors the old page stays online.
if (!response.ok && response.status !== 404) throw new Error(`GitHub answered with ${response.status}`);

let release;
if (response.ok) {
  const { tag_name: tag, assets } = await response.json();
  const setup = assets.find(asset => asset.name.endsWith('Setup.exe'));
  if (!setup) throw new Error(`${tag} has no installer`);
  if (!/^v[\d.]+$/.test(tag) || !/^[\w.-]+$/.test(setup.name)) throw new Error(`Unexpected name: ${tag}, ${setup.name}`);
  // The link always leads to the latest version, even if the page was not updated.
  release = { VERSION: tag.slice(1), DOWNLOAD: `https://github.com/${repository}/releases/latest/download/${setup.name}` };
}

await cp('site', target, { recursive: true });
for (const file of ['index.html', 'en/index.html', 'impressum.html', 'en/imprint.html']) {
  let page = await readFile(`${target}/${file}`, 'utf8');
  if (file.endsWith('index.html')) {
    const parts = /<!--download-->(.*?)<!--release (.*?) \/download-->/s;
    if (!parts.test(page)) throw new Error(`${file}: download marker is missing`);
    page = page.replace(parts, release ? '$2' : '$1');
  }
  const values = { ...contact, ...release };
  page = page.replace(/\{\{(\w+)\}\}/g, (_, key) => {
    if (!(key in values)) throw new Error(`${file}: ${key} is unknown`);
    return values[key];
  });
  await writeFile(`${target}/${file}`, page);
}
console.log(response.ok ? 'Page built with download' : 'Page built without download, there is no release yet');
