# project-page Specification

## Purpose

Shows Hopp to people who do not know it yet and gives them the latest installer.

## Requirements

### Requirement: Download the latest version
The page SHALL offer the installer of the latest release and show its version.

#### Scenario: Release exists
- **WHEN** a visitor clicks the download button
- **THEN** the browser directly downloads the installer of the latest release

#### Scenario: No release yet
- **WHEN** there is no public release
- **THEN** the page says that the download will be available soon and shows no download link

### Requirement: Keep the page current
The system SHALL update the page after each push to `main` and after each published release.

#### Scenario: Push to main
- **WHEN** a contributor pushes a change of the page to `main`
- **THEN** the public page shows it without more steps

#### Scenario: New release
- **WHEN** a release becomes public
- **THEN** the page shows the new version without a second push

#### Scenario: Release cannot be read
- **WHEN** an error prevents the system from finding the latest release
- **THEN** the update fails visibly and the previous page stays online

### Requirement: Try the flyout
The page SHALL show the flyout above a dark and a light taskbar. Visitors SHALL be able to turn the headset on and off, change the battery level and use the controls in the flyout.

#### Scenario: Headset turned off
- **WHEN** the visitor turns the headset off
- **THEN** the mark in the flyout moves to the other audio output and the taskbar icon shows the logo

#### Scenario: Low battery
- **WHEN** the visitor decreases the battery level to 20 % or less
- **THEN** the battery icon becomes red

### Requirement: Explain the program
The page SHALL say what Hopp does, name the supported headsets and explain the installation. It SHALL also explain the Windows warning for programs without a signature.

#### Scenario: Windows warns
- **WHEN** a visitor reads the installation note
- **THEN** the note tells them that Windows can show a warning about the installer, why it does this and how to continue

### Requirement: German and English
The page, the demo, the Impressum and the privacy notice SHALL be available in German and English. Visitors whose browser does not list German SHALL get the English page. Each page SHALL link to the other language.

#### Scenario: English browser
- **WHEN** a visitor without German in the browser settings opens the page address
- **THEN** the English page opens

#### Scenario: Language changed by hand
- **WHEN** this visitor changes to German
- **THEN** the German page opens and stays

### Requirement: Donations
The page SHALL link to GitHub Sponsors and Ko-fi and say that a donation is voluntary.

#### Scenario: Donation link
- **WHEN** a visitor clicks one of the two links
- **THEN** the donation page of `Dirnei` opens at that provider

### Requirement: Impressum and privacy
The page SHALL link to an Impressum with the name, address and email of the responsible person. It SHALL also link to a privacy notice about the page and the update check of the program.

#### Scenario: Impressum opened
- **WHEN** a visitor clicks the link in the footer
- **THEN** they see the contact details and the privacy notice

#### Scenario: Contact details missing
- **WHEN** the page build has no name, address or email
- **THEN** the update fails visibly and publishes nothing

### Requirement: No third-party requests
The page SHALL load all its content from its own address.

#### Scenario: Page opened
- **WHEN** a visitor opens the page
- **THEN** the browser contacts no other server until the visitor clicks a link

### Requirement: Usable on every device
The page SHALL work on phones and with a keyboard, and obey the setting for reduced motion.

#### Scenario: Phone
- **WHEN** a visitor opens the page on a screen with a width of 360 pixels
- **THEN** the visitor can read everything and does not have to scroll sideways

#### Scenario: Keyboard
- **WHEN** a visitor uses only the keyboard
- **THEN** the visitor can reach and operate all controls, and the focus is visible
