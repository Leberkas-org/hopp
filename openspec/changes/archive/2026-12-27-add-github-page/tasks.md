# Tasks

## 1. Prepare

- [x] 1.1 Copy the mockup source to `site/index.html` and add Outfit as WOFF2 with its license; verify the page opens from disk with the right heading font and no request to another server

## 2. Page

- [x] 2.1 Reduce the demo to the chosen icon and match text and controls to the real flyout; verify headset switch, battery slider, red at 20 % and all flyout controls in both scenes
- [x] 2.2 Add download area, supported headsets, setup steps with the Windows warning and a link to the repository; verify both the release and the "coming soon" version with filled-in placeholders
- [x] 2.3 Verify at 360 pixels, by keyboard only and with reduced motion, using screenshots in a browser
- [x] 2.4 Add `site/impressum.html` with the privacy notice, filled from environment variables; verify filled-in details, escaped characters and that a missing value stops the build
- [x] 2.5 Add donation links to the page and `.github/FUNDING.yml`, and use the GitHub logo for the repository link; verify the links and that no provider content is loaded
- [x] 2.6 Add English pages in `site/en/`, share style and demo, and give the footer its own bar; verify forwarding, switching back, that no German text is left and the layout at 360 pixels

## 3. Deployment

- [x] 3.1 Add `.github/workflows/pages.yml` for pushes to `main` and manual starts, filling in version and link; verify the fill-in step locally for a release, no release and an API error
- [x] 3.2 Add the step to `release.yml` that starts the page workflow on `main`; verify the workflow may start other workflows and names the page workflow correctly
- [x] 3.3 Add a link to the page to the README; verify it matches the page address
