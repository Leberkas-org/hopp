# Design

## Context

See proposal.md for motivation. The design is the mockup at https://claude.ai/artifact/QW2XvsstnjNbZ7pkBD4NyZ, a single HTML file without a framework. It is only visible to its owner, so its source has to be copied into the repository first. The page will be at `https://leberkas-org.github.io/hopp/`, below a path, so all links to its own files are relative.

## Goals / Non-Goals

**Goals:**
- Plain HTML, CSS and JavaScript that can be opened from disk.

**Non-Goals:**
- A site generator, own domain, visitor statistics.

## Decisions

**Static files in `site/`, one placeholder step.** The workflow runs `.github/build-page.mjs`, which copies the folder and fills in version and download link. Alternatives: a site generator is too much for one page. Asking the GitHub API in the browser would contact another server on every visit.

**What stays from the mockup.** Yellow page, logo, both scenes, the headset switch and the battery slider. The comparison of five tray icons goes, because "Number and battery" was chosen. Its drawing code for the other four goes too. The flyout is matched to the real one, including the switch "Mit Windows starten", and uses neutral device names.

**Download link from the release itself.** The workflow reads the latest release and takes the file whose name ends in `Setup.exe`, linked through `releases/latest/download/<name>`. The link stays correct even if a page update is missed. "No release" (404) gives the "coming soon" version, any other error stops the workflow.

**The release starts the page workflow on `main`.** A release published with the workflow's own token does not trigger other workflows. Starting one explicitly is the documented exception. `release.yml` therefore ends with `gh workflow run pages.yml --ref main` and needs write access to actions. Running on `main` instead of the tag also avoids being refused if the `github-pages` environment only allows the default branch.

**Font served from `site/`.** Outfit is used for the heading only, as one WOFF2 file with its license beside it. The mockup loads it from Google, which would send visitors' IP addresses there.

**One HTML file per language, shared style and demo.** The German pages are in `site/`, the English ones in `site/en/`. `demo.js` holds the demo's texts in both languages and picks them by the page's language. Texts are written directly in the pages, so each reads naturally and works without JavaScript. The German page forwards other browsers to the English one, and the link back carries `#de` so that it stays. This needs no stored preference, so no consent either.

**Contact details from the environment.** `build-page.mjs` fills them into `site/impressum.html` from `IMPRESSUM_NAME`, `IMPRESSUM_ADDRESS` and `IMPRESSUM_EMAIL` and stops if one is missing. This keeps a private address out of the Git history, where it could not be removed later. They are secrets, because plain variables appear in the public build log.

## Risks / Trade-offs

- [Pages is not enabled and only a repository admin can do it] → has to be done once before the first push. Until then the deployment fails but nothing else does.
- [The page drifts from the real flyout] → accepted, it is a demo. Changes to the flyout should be checked against it.
- [Two updates at once] → the workflow allows one deployment at a time.
- [The battery number uses Segoe UI, which other systems lack] → a system font is used there and looks slightly different.
