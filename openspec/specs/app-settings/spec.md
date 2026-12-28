# app-settings Specification

## Purpose

Lets the user choose audio outputs for each PC without a change to the code. Keeps these choices after a restart.

## Requirements

### Requirement: Choose audio outputs
The system SHALL offer a flyout above the taskbar that lists the active audio outputs. The user SHALL be able to choose one for "in use" and one for "not in use". When the switch for calls is on, the user SHALL be able to choose the same for calls.

#### Scenario: Audio output chosen
- **WHEN** the user chooses an audio output for "not in use"
- **THEN** Hopp uses it from the next switch on, without a restart

### Requirement: Show the active audio output
The flyout SHALL mark which of the two audio outputs belongs to the current headset state. When the state is unknown, it SHALL show the reason.

#### Scenario: Headset turned off while open
- **WHEN** the headset changes to not in use while the flyout is open
- **THEN** the mark moves to the "not in use" audio output

### Requirement: Open and close the flyout
The system SHALL open the flyout when the user clicks the taskbar icon or starts the program again. It SHALL close the flyout when the user pushes Escape or clicks elsewhere.

#### Scenario: Started again
- **WHEN** the program runs and the user starts the program again
- **THEN** the program that already runs opens the flyout

#### Scenario: Click elsewhere
- **WHEN** the flyout is open and the user clicks a different window
- **THEN** the flyout closes

### Requirement: Keep settings
The system SHALL keep the chosen audio outputs, the call setting and the color after a restart.

#### Scenario: PC restarted
- **WHEN** the PC restarts
- **THEN** the same audio outputs and color apply

#### Scenario: Settings unreadable
- **WHEN** the program cannot read the stored settings
- **THEN** the program starts without configured audio outputs and logs the problem

### Requirement: Start with Windows
The flyout SHALL offer a switch to start Hopp at sign-in. The switch SHALL be off until the user turns it on. It SHALL work without admin rights.

#### Scenario: Turned on
- **WHEN** the user turns the switch on and signs in again
- **THEN** Hopp runs and no window appears

#### Scenario: Turned off
- **WHEN** the user turns the switch off and signs in again
- **THEN** Hopp does not run

#### Scenario: Earlier scheduled task
- **WHEN** the scheduled task `Hopp` from an earlier version exists and the user changes the switch
- **THEN** Hopp removes the task and only the switch controls if Hopp starts

#### Scenario: Change fails
- **WHEN** Hopp cannot change the setting in Windows
- **THEN** the switch shows the actual state and the log contains the reason
