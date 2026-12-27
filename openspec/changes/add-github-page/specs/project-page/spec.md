# Spec Delta

## Purpose

Presents Hopp to people who do not know it yet and gives them the latest installer.

## ADDED Requirements

### Requirement: Download the latest version
The page SHALL offer the installer of the latest release and show its version.

#### Scenario: Release exists
- **WHEN** a visitor clicks the download button
- **THEN** the installer of the latest release is downloaded directly

#### Scenario: No release yet
- **WHEN** no release has been published
- **THEN** the page says the download is coming soon and shows no download link

### Requirement: Keep the page current
The page SHALL be updated after every push to `main` and after every published release.

#### Scenario: Push to main
- **WHEN** a change to the page is pushed to `main`
- **THEN** the public page shows it without further steps

#### Scenario: New release
- **WHEN** a release is published by a version tag
- **THEN** the page shows the new version without another push

#### Scenario: Release cannot be read
- **WHEN** the latest release cannot be determined because of an error
- **THEN** the update fails visibly and the previous page stays online

### Requirement: Try the flyout
The page SHALL show the flyout above a taskbar in dark and light. Visitors SHALL be able to switch the headset on and off, change the battery level and use the controls in the flyout.

#### Scenario: Headset switched off
- **WHEN** the visitor switches the headset off
- **THEN** the mark in the flyout moves to the other output and the taskbar icon shows the logo

#### Scenario: Low battery
- **WHEN** the visitor lowers the battery to 20 % or less
- **THEN** the battery icon turns red

### Requirement: Explain setup
The page SHALL name the supported headsets and explain in German how to install Hopp, including the Windows warning for unsigned programs.

#### Scenario: Windows warns
- **WHEN** a visitor reads the setup steps
- **THEN** they learn that Windows may warn about the installer, why it does and how to continue

### Requirement: No third-party requests
The page SHALL load everything it shows from its own address.

#### Scenario: Page opened
- **WHEN** a visitor opens the page
- **THEN** the browser contacts no other server until the visitor clicks a link

### Requirement: Usable on every device
The page SHALL work on phones and with a keyboard, and respect reduced motion.

#### Scenario: Phone
- **WHEN** the page is opened on a screen 360 pixels wide
- **THEN** everything is readable without scrolling sideways

#### Scenario: Keyboard
- **WHEN** a visitor uses only the keyboard
- **THEN** all controls can be reached and operated, with visible focus
