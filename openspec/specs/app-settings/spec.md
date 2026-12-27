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

### Requirement: Start with Windows
The flyout SHALL offer a switch for starting Hopp at sign-in. It SHALL be off until the user turns it on, and work without admin rights.

#### Scenario: Turned on
- **WHEN** the user turns the switch on and signs in again
- **THEN** Hopp runs and no window appears

#### Scenario: Turned off
- **WHEN** the user turns the switch off and signs in again
- **THEN** Hopp is not running

#### Scenario: Earlier scheduled task
- **WHEN** the scheduled task `Hopp` from an earlier version exists and the user changes the switch
- **THEN** the task is removed and only the switch decides whether Hopp starts

#### Scenario: Change fails
- **WHEN** the setting cannot be changed in Windows
- **THEN** the switch shows the actual state and the log contains the reason
