# automatic-updates Specification

## Purpose

Keeps installed copies of Hopp on the latest published version without clicks and without interrupting sound that is in use.

## Requirements

### Requirement: Look for updates
An installed copy SHALL look for a newer published version at program start and once a day, and download it in the background.

#### Scenario: New version published
- **WHEN** a newer version is published while Hopp is running
- **THEN** it is downloaded within a day while monitoring continues

#### Scenario: Not installed
- **WHEN** a self-built copy runs that was not set up by the installer
- **THEN** it does not look for updates

### Requirement: Install without disturbing
The system SHALL install a downloaded update without asking, but only while the headset is not in use and the flyout is closed.

#### Scenario: Headset in use
- **WHEN** an update is ready while the headset is in use
- **THEN** Hopp keeps running, and installs the update once the headset has not been in use for a minute

#### Scenario: Flyout open
- **WHEN** an update is ready, the headset is not in use and the flyout is open
- **THEN** the update is installed a minute after the flyout is closed

#### Scenario: State unknown
- **WHEN** an update is ready and the headset state is unknown
- **THEN** Hopp does not restart

### Requirement: Install at the next start
The system SHALL install an update that is still waiting when Hopp is started and is not already running.

#### Scenario: PC restarted
- **WHEN** an update was downloaded but not installed and the user signs in again
- **THEN** the update is installed and Hopp runs in the new version

#### Scenario: Started again while running
- **WHEN** an update is waiting, Hopp is running and the user starts Hopp again
- **THEN** the flyout opens and the running program is not restarted

### Requirement: Invisible update
The system SHALL show no window while it installs an update, and run again afterwards.

#### Scenario: Update installed
- **WHEN** an update is installed
- **THEN** no window appears, the icon returns to the taskbar and the log names the new version

### Requirement: Failed updates
A failed check, download or installation SHALL be logged and SHALL NOT stop monitoring or cause repeated restarts.

#### Scenario: No internet
- **WHEN** the check for updates fails
- **THEN** the log contains the reason, monitoring continues and the next check follows a day later

#### Scenario: Installation fails
- **WHEN** Hopp runs in the old version after an attempted installation
- **THEN** it does not try again before the next daily check or the next start by the user or Windows
