# app-language Specification

## Purpose

Makes Hopp usable for people who do not read German, without a setting they would have to find first.

## Requirements

### Requirement: Follow the Windows language
The system SHALL use German when the display language of Windows is German, whatever the region, and English otherwise.

#### Scenario: Austrian German
- **WHEN** the Windows display language is German (Austria)
- **THEN** Hopp shows German texts

#### Scenario: French
- **WHEN** the Windows display language is French
- **THEN** Hopp shows English texts

#### Scenario: Language changed
- **WHEN** the user changes the Windows display language and signs in again
- **THEN** Hopp uses the matching language

### Requirement: One language everywhere
The system SHALL use the same language in the flyout, the tooltip of the taskbar icon, the command line and the log. Device names and error details provided by Windows are shown as they are.

#### Scenario: English flyout
- **WHEN** the flyout is opened on an English Windows while the headset is in use with 75 %
- **THEN** it shows "Headset on, battery 75%" and no German text of its own

#### Scenario: English query
- **WHEN** `--once` is run on an English Windows
- **THEN** the state is printed in English and the exit code is the same as in German

### Requirement: Settings independent of the language
Changing the language SHALL NOT change any stored setting.

#### Scenario: Colour chosen in German
- **WHEN** the colour "Blau" was chosen and Hopp then runs in English
- **THEN** the battery stays blue and the flyout marks "Blue"
