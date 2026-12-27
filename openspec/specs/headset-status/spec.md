# headset-status Specification

## Purpose

Determines from the USB station whether the headset is in use and how full its battery is, for every supported headset.

## Requirements

### Requirement: Station detection
The system SHALL find a connected station of a supported headset (Astro A50 Gen 5, Arctis Nova Pro Wireless) without the manufacturer's software.

#### Scenario: Supported station connected
- **WHEN** a supported station is connected
- **THEN** the system reads its status without any configuration

#### Scenario: Station plugged in later
- **WHEN** no station is found and one is connected later
- **THEN** the system starts reading its status without a restart

### Requirement: A50 use state
The system SHALL report the A50 as not in use while it is in the dock and as in use otherwise.

#### Scenario: A50 taken out
- **WHEN** the A50 is taken out of the dock
- **THEN** the state changes to in use

#### Scenario: A50 docked
- **WHEN** the A50 is put into the dock
- **THEN** the state changes to not in use

### Requirement: Nova Pro use state
The system SHALL report the Nova Pro Wireless as not in use while it is off and as in use while it is on.

#### Scenario: Nova switched off
- **WHEN** the headset is switched off
- **THEN** the state changes to not in use

#### Scenario: Nova switched on
- **WHEN** the headset is switched on
- **THEN** the state changes to in use

#### Scenario: Nova on with cable
- **WHEN** the headset is on and the charging cable is plugged in or unplugged
- **THEN** the state stays in use

#### Scenario: Nova off with cable
- **WHEN** the headset is off and the charging cable is plugged in
- **THEN** the state is not in use

### Requirement: Battery level
The system SHALL provide the battery level in percent while the headset is in use.

#### Scenario: Nova battery steps
- **WHEN** the Nova station reports level 4 of 8
- **THEN** the battery level is 50 %

### Requirement: Unknown state
The system SHALL report the state as unknown when the station is missing, does not answer or reports a state value the system does not know.

#### Scenario: Station silent
- **WHEN** the station has not answered for 7 seconds
- **THEN** the state is unknown

#### Scenario: Unrecognised state value
- **WHEN** the station reports a state value the system does not know
- **THEN** the state is unknown and the value is logged

### Requirement: Reconnect a silent A50 station
The system SHALL reconnect the USB port of a silent A50 station, at most 3 times in a row and at least 30 seconds apart.

#### Scenario: Station silent after PC start
- **WHEN** the A50 station is connected but does not answer
- **THEN** its USB port is reconnected

#### Scenario: Station answers again
- **WHEN** the station answers after a reconnect
- **THEN** the attempt count starts again at zero
