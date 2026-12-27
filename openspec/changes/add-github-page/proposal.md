# Proposal

## Why

Hopp has no place that shows what it does and offers it for download. The interactive mockup of the flyout already explains the program at a glance, so it becomes the project page.

## What Changes

- A German project page on GitHub Pages, based on the flyout mockup: yellow look, logo and clickable flyouts in dark and light.
- A download button for the installer of the latest release, with its version. Before the first release it says that the download is coming soon.
- Supported headsets, short setup steps and a note about the Windows warning for unsigned programs.
- The page is deployed on every push to `main` and after every release.

## Capabilities

### New Capabilities

- `project-page`: what the public page shows and offers, and when it is updated

### Modified Capabilities

None.

## Impact

- New folder `site/` and new workflow `.github/workflows/pages.yml`.
- `.github/workflows/release.yml` gets a final step that updates the page. It comes from the change `add-installer-and-updates`, which also provides the installer.
- Pages has to be set to "GitHub Actions" once in the repository settings, by an admin of `Leberkas-org/hopp`.
- README gets a link to the page.
