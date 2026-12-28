# Spec Delta

## ADDED Requirements

### Requirement: Recover a silent A50 station
The system SHALL try to recover a connected but silent A50 station with normal user rights: first by opening the connection again, then by sending the battery request over a different USB route. Each step gets 7 seconds for an answer and is tried once per outage. An outage ends when the station answers or is no longer found. The system SHALL NOT ask for admin rights or change settings of the station.

#### Scenario: Station silent after PC start
- **WHEN** the A50 station is connected but has not answered for 7 seconds
- **THEN** the state is unknown and the connection is opened again

#### Scenario: Opening again does not help
- **WHEN** the station stays silent for 7 seconds on the new connection
- **THEN** the battery request is sent over the other USB route

#### Scenario: Requests fail
- **WHEN** sending a request to the silent station fails or times out
- **THEN** the outage continues and the next step still follows

#### Scenario: Station answers again
- **WHEN** the station answers during or after any step
- **THEN** its state is shown as usual and a later outage starts with the first step

#### Scenario: Other headset silent
- **WHEN** a Nova Pro Wireless station does not answer
- **THEN** the state is unknown and no recovery step is tried

### Requirement: Ask the user to replug the station
The system SHALL show in the flyout that the A50 station does not answer and that its USB cable should be unplugged briefly and plugged back in, once every recovery step has failed. It SHALL NOT open a window or show a notification for this.

#### Scenario: All steps failed
- **WHEN** the station is still silent 7 seconds after the last step
- **THEN** the flyout shows the request to replug the station

#### Scenario: Station replugged
- **WHEN** the user unplugs the station, plugs it back in and it answers
- **THEN** the request disappears and the state is shown without a restart of Hopp

#### Scenario: Station answers late
- **WHEN** the station starts to answer without being replugged
- **THEN** the request disappears

### Requirement: Diagnostic log of an outage
The system SHALL log for every outage of an A50 station when it began and under which conditions, each recovery step with its result, and how it ended. The number of lines SHALL NOT grow with the length of the outage.

#### Scenario: Outage begins
- **WHEN** the station is found to be silent
- **THEN** the log names the station's device path, the time since the last answer or that there was none, the time since the connection was opened and since Windows started, the number of requests sent and failed, the number of other reports received with the start of the last one, and whether G HUB is running

#### Scenario: Recovery step
- **WHEN** a recovery step runs
- **THEN** the log names the step and whether it could be carried out, with the Windows error code if not

#### Scenario: Outage ends
- **WHEN** the station answers again or is no longer found
- **THEN** the log names the length of the outage and the last step before it ended

#### Scenario: Long outage
- **WHEN** the station stays silent for hours after the last step
- **THEN** no further lines are added until something changes

### Requirement: Sleep is not silence
The system SHALL NOT count time during which the PC was asleep as silence of the station.

#### Scenario: PC wakes up
- **WHEN** the PC wakes up and the station answers within 7 seconds
- **THEN** no outage begins and the log contains the length of the pause

#### Scenario: Station silent after waking up
- **WHEN** the station has not answered for 7 seconds since the PC woke up
- **THEN** an outage begins

## REMOVED Requirements

### Requirement: Reconnect a silent A50 station
**Reason**: Resetting the USB port needs admin rights, which an installed Hopp never has.
**Migration**: Replaced by "Recover a silent A50 station" and "Ask the user to replug the station". The task `Reconnect A50 station` can be deleted.
