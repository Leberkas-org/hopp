# Spec Delta

## MODIFIED Requirements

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
