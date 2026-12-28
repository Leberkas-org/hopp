# automatic-updates Specification

## Purpose

Keeps installed copies of Hopp on the latest published version. The user does not have to click, and an update does not interrupt sound that is in use.

## Requirements

### Requirement: Look for updates
An installed copy SHALL look for a newer published version at program start and one time each day. It SHALL download this version in the background.

#### Scenario: New version published
- **WHEN** a newer version becomes public while Hopp runs
- **THEN** Hopp downloads it in less than a day and continues to monitor the headset

#### Scenario: Not installed
- **WHEN** a self-built copy runs that does not come from the installer
- **THEN** it does not look for updates

### Requirement: Install without disturbance
The system SHALL install a downloaded update without a question to the user. It SHALL do this only while the headset is not in use and the flyout is closed.

#### Scenario: Headset in use
- **WHEN** an update is ready while the headset is in use
- **THEN** Hopp continues to run, and installs the update when the headset is not in use for a minute

#### Scenario: Flyout open
- **WHEN** an update is ready, the headset is not in use and the flyout is open
- **THEN** Hopp installs the update a minute after the flyout closes

#### Scenario: State unknown
- **WHEN** an update is ready and the headset state is unknown
- **THEN** Hopp does not restart

### Requirement: Install at the next start
When Hopp starts and does not already run, the system SHALL install an update that still waits.

#### Scenario: PC restarted
- **WHEN** a downloaded update waits for its installation and the user signs in again
- **THEN** Hopp installs the update and runs in the new version

#### Scenario: Started again while it runs
- **WHEN** an update waits, Hopp runs and the user starts Hopp again
- **THEN** the flyout opens and the program that already runs does not restart

### Requirement: Invisible update
The system SHALL show no window while it installs an update, and SHALL run again after that.

#### Scenario: Update installed
- **WHEN** Hopp installs an update
- **THEN** no window appears, the icon comes back to the taskbar and the log names the new version

### Requirement: Failed updates
The system SHALL log a failed check, download or installation. Such a failure SHALL NOT stop the monitoring of the headset or cause repeated restarts.

#### Scenario: No internet
- **WHEN** the check for updates fails
- **THEN** the log contains the reason, Hopp continues to monitor the headset and the next check follows a day later

#### Scenario: Installation fails
- **WHEN** Hopp runs in the old version after it tried an installation
- **THEN** it does not try again before the next daily check or the next start by the user or Windows
