# app-settings Specification

## Purpose

Lets the user choose output devices per PC without editing code, and keeps these choices across restarts.

## Requirements

### Requirement: Choose outputs
The system SHALL offer a flyout above the taskbar that lists the active output devices and lets the user choose one for "in use" and one for "not in use", and the same for calls when switching calls is on.

#### Scenario: Output chosen
- **WHEN** the user chooses an output for "not in use"
- **THEN** it is used from the next switch on without a restart

### Requirement: Show the active output
The flyout SHALL mark which of the two outputs belongs to the current headset state and show the reason when the state is unknown.

#### Scenario: Headset switched off while open
- **WHEN** the headset changes to not in use while the flyout is open
- **THEN** the mark moves to the "not in use" output

### Requirement: Open and close the flyout
The system SHALL open the flyout by a click on its taskbar icon or by starting the program again, and close it on Escape or a click elsewhere.

#### Scenario: Started again
- **WHEN** the program is running and the user starts the program again
- **THEN** the running program opens the flyout

#### Scenario: Click elsewhere
- **WHEN** the flyout is open and the user clicks another window
- **THEN** the flyout closes

### Requirement: Keep settings
The system SHALL keep the chosen outputs, the call setting and the colour across restarts.

#### Scenario: PC restarted
- **WHEN** the PC is restarted
- **THEN** the same outputs and colour apply

#### Scenario: Settings unreadable
- **WHEN** the stored settings cannot be read
- **THEN** the program starts without configured outputs and logs the problem
