# app-language Specification

## Purpose

Makes Hopp usable for people who do not read German. They do not have to find a setting first.

## Requirements

### Requirement: Follow the Windows language
The system SHALL use German when the display language of Windows is German, for all regions. For all other display languages, it SHALL use English.

#### Scenario: Austrian German
- **WHEN** the Windows display language is German (Austria)
- **THEN** Hopp shows German texts

#### Scenario: French
- **WHEN** the Windows display language is French
- **THEN** Hopp shows English texts

#### Scenario: Language changed
- **WHEN** the user changes the Windows display language and signs in again
- **THEN** Hopp uses the applicable language

### Requirement: One language everywhere
The system SHALL use the same language in the flyout, the tooltip of the taskbar icon, the command line and the log. It SHALL NOT translate device names and error details from Windows.

#### Scenario: English flyout
- **WHEN** the user opens the flyout on an English Windows while the headset is in use with 75 %
- **THEN** the flyout shows "Headset on, battery 75%" and no German text of its own

#### Scenario: English query
- **WHEN** the user runs `--once` on an English Windows
- **THEN** Hopp prints the state in English and the exit code is the same as in German

### Requirement: Settings independent of the language
A change of the language SHALL NOT change a stored setting.

#### Scenario: Color chosen in German
- **WHEN** the user chooses blue in German and Hopp then runs in English
- **THEN** the battery stays blue and the flyout marks "Blue"
