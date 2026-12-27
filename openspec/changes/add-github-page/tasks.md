# Tasks

## 1. Prepare

- [ ] 1.1 Have the repository's Pages source set to "GitHub Actions"; verify the settings page shows it
- [ ] 1.2 Copy the mockup source to `site/index.html` and add Outfit as WOFF2 with its license; verify the page opens from disk with the right heading font and no request to another server

## 2. Page

- [ ] 2.1 Reduce the demo to the chosen icon and match text and controls to the real flyout; verify headset switch, battery slider, red at 20 % and all flyout controls in both scenes
- [ ] 2.2 Add download area, supported headsets, setup steps with the Windows warning and a link to the repository; verify both the release and the "coming soon" version with filled-in placeholders
- [ ] 2.3 Verify at 360 pixels, by keyboard only and with reduced motion, using screenshots in a browser

## 3. Deployment

- [ ] 3.1 Add `.github/workflows/pages.yml` for pushes to `main` and manual starts, filling in version and link; verify the fill-in step locally for a release, no release and an API error
- [ ] 3.2 Push after the user agrees; verify the public page is online and says "coming soon" if there is no release yet
- [ ] 3.3 Add the step to `release.yml` that starts the page workflow on `main` (needs `add-installer-and-updates` task 5.1); verify with the next release that the page shows the new version and the button downloads the installer
- [ ] 3.4 Add a link to the page to the README; verify it opens
