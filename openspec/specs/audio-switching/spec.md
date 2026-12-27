# audio-switching Specification

## Purpose

Sets the Windows default output device to match whether the headset is in use, without overriding manual choices.

## Requirements

### Requirement: Switch output on state change
The system SHALL set the configured output as Windows default for sound at program start and whenever the headset changes between in use and not in use. A restart by which a running program installs an update SHALL NOT count as a program start.

#### Scenario: Headset comes into use
- **WHEN** the state changes to in use
- **THEN** the "in use" output becomes the default device

#### Scenario: Headset no longer in use
- **WHEN** the state changes to not in use
- **THEN** the "not in use" output becomes the default device

#### Scenario: Restart for an update
- **WHEN** the user has selected another output in Windows and Hopp restarts for an update while the headset stays not in use
- **THEN** the user's selection stays

#### Scenario: Headset switched on during the restart
- **WHEN** the headset comes into use while Hopp restarts for an update
- **THEN** the "in use" output becomes the default device

### Requirement: Switch calls
The system SHALL switch the Windows default device for communications only when the user has turned this on. Without its own choice, the call device SHALL be the same as the sound output.

#### Scenario: Calls turned off
- **WHEN** switching calls is off and the headset state changes
- **THEN** the default device for communications stays unchanged

#### Scenario: Own call device
- **WHEN** switching calls is on and a call device is chosen for the new state
- **THEN** that device becomes the default for communications

#### Scenario: No own call device
- **WHEN** switching calls is on and no call device is chosen for the new state
- **THEN** the sound output also becomes the default for communications

### Requirement: Keep manual choice
The system SHALL NOT change the output while the headset state stays the same.

#### Scenario: User picks another device
- **WHEN** the user selects another output in Windows and the headset state does not change
- **THEN** the user's selection stays

#### Scenario: Unknown state in between
- **WHEN** the state becomes unknown and then returns to its previous value
- **THEN** the output is not changed

### Requirement: Retry when the device is missing
The system SHALL retry a failed switch up to 5 times, 10 seconds apart, as long as the headset state stays the same.

#### Scenario: Device appears late
- **WHEN** the output device is missing at first and appears within the retries
- **THEN** it becomes the default device

### Requirement: No output configured
The system SHALL leave the output unchanged for a state that has no configured output.

#### Scenario: First start
- **WHEN** no outputs have been chosen yet
- **THEN** the Windows default output is not changed
