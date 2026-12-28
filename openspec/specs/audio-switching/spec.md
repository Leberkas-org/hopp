# audio-switching Specification

## Purpose

Sets the Windows default audio output to agree with the use of the headset. Does not override manual choices.

## Requirements

### Requirement: Switch the audio output on state change
The system SHALL set the configured audio output as the Windows default for sound at program start. It SHALL do the same each time the headset changes between in use and not in use. A restart of the program to install an update SHALL NOT count as a program start.

#### Scenario: Headset comes into use
- **WHEN** the state changes to in use
- **THEN** the "in use" audio output becomes the default

#### Scenario: Headset no longer in use
- **WHEN** the state changes to not in use
- **THEN** the "not in use" audio output becomes the default

#### Scenario: Restart for an update
- **WHEN** the user selects a different audio output in Windows, and then Hopp restarts for an update while the headset stays not in use
- **THEN** the selection of the user stays

#### Scenario: Headset turned on during the restart
- **WHEN** the headset comes into use while Hopp restarts for an update
- **THEN** the "in use" audio output becomes the default

### Requirement: Switch calls
The system SHALL switch the Windows default audio output for communications only when the user turns this on. When the user does not choose an audio output for calls, calls SHALL use the audio output for sound.

#### Scenario: Calls turned off
- **WHEN** the switch for calls is off and the headset state changes
- **THEN** the default audio output for communications does not change

#### Scenario: Separate audio output for calls
- **WHEN** the switch for calls is on and the new state has an audio output for calls
- **THEN** that audio output becomes the default for communications

#### Scenario: No separate audio output for calls
- **WHEN** the switch for calls is on and the new state has no audio output for calls
- **THEN** the audio output for sound also becomes the default for communications

### Requirement: Keep manual choice
The system SHALL NOT change the audio output while the headset state stays the same.

#### Scenario: User selects a different audio output
- **WHEN** the user selects a different audio output in Windows and the headset state does not change
- **THEN** the selection of the user stays

#### Scenario: Unknown state in between
- **WHEN** the state becomes unknown and then goes back to its previous value
- **THEN** the audio output does not change

### Requirement: Retry when the audio output is missing
The system SHALL retry a failed switch a maximum of 5 times, at intervals of 10 seconds, while the headset state stays the same.

#### Scenario: Audio output appears late
- **WHEN** the audio output is missing at first and appears during the retries
- **THEN** it becomes the default

### Requirement: No audio output configured
The system SHALL NOT change the audio output for a state that has no configured audio output.

#### Scenario: First start
- **WHEN** the user did not choose audio outputs yet
- **THEN** the Windows default audio output does not change
