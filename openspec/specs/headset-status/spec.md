# headset-status Specification

## Purpose

Finds out from the USB station if the headset is in use and how full its battery is. Does this for each supported headset.

## Requirements

### Requirement: Station detection
The system SHALL find a connected station of a supported headset without the software of the manufacturer. The supported headsets are the Astro A50 Gen 5 and the Arctis Nova Pro Wireless.

#### Scenario: Supported station connected
- **WHEN** the user connects a supported station
- **THEN** the system reads its status without a configuration

#### Scenario: Station connected later
- **WHEN** the system finds no station and the user connects one later
- **THEN** the system starts to read its status without a restart

### Requirement: A50 use state
The system SHALL report the A50 as not in use while it is in the station. At all other times, it SHALL report the A50 as in use.

#### Scenario: A50 removed from the station
- **WHEN** the user removes the A50 from the station
- **THEN** the state changes to in use

#### Scenario: A50 put into the station
- **WHEN** the user puts the A50 into the station
- **THEN** the state changes to not in use

### Requirement: Nova Pro use state
The system SHALL report the Nova Pro Wireless as not in use while it is off and as in use while it is on.

#### Scenario: Nova turned off
- **WHEN** the user turns the headset off
- **THEN** the state changes to not in use

#### Scenario: Nova turned on
- **WHEN** the user turns the headset on
- **THEN** the state changes to in use

#### Scenario: Nova on with cable
- **WHEN** the headset is on and the user connects or disconnects the charging cable
- **THEN** the state stays in use

#### Scenario: Nova off with cable
- **WHEN** the headset is off and the user connects the charging cable
- **THEN** the state is not in use

### Requirement: Battery level
The system SHALL provide the battery level in percent while the headset is in use.

#### Scenario: Nova battery steps
- **WHEN** the Nova station reports level 4 of 8
- **THEN** the battery level is 50 %

### Requirement: Unknown state
The system SHALL report the state as unknown when the station is missing or does not answer. It SHALL do the same when the station reports a state value that the system does not know.

#### Scenario: Station silent
- **WHEN** the station gives no answer for 7 seconds
- **THEN** the state is unknown

#### Scenario: Unknown state value
- **WHEN** the station reports a state value that the system does not know
- **THEN** the state is unknown and the system logs the value

### Requirement: Recover a silent A50 station
The system SHALL try to recover a connected but silent A50 station with usual user rights. In the first step, the system opens the connection again. In the second step, it sends the battery request through a different USB route.

The system SHALL wait 7 seconds for an answer after each step. It SHALL try each step one time per outage. An outage ends when the station answers or when the system does not find it anymore. The system SHALL NOT ask for admin rights or change settings of the station.

#### Scenario: Station silent after PC start
- **WHEN** the A50 station is connected but gives no answer for 7 seconds
- **THEN** the state is unknown and the system opens the connection again

#### Scenario: New connection does not help
- **WHEN** the station stays silent for 7 seconds on the new connection
- **THEN** the system sends the battery request through the other USB route

#### Scenario: Requests fail
- **WHEN** a request to the silent station fails or times out
- **THEN** the outage continues and the next step still follows

#### Scenario: Station answers again
- **WHEN** the station answers during or after a step
- **THEN** the system shows its state as usual and a later outage starts with the first step

#### Scenario: Other headset silent
- **WHEN** a Nova Pro Wireless station does not answer
- **THEN** the state is unknown and the system tries no recovery step

### Requirement: Ask the user to reconnect the station
When all recovery steps fail, the flyout SHALL show that the A50 station does not answer. It SHALL tell the user to disconnect the USB cable of the station for a short time and to connect it again. The system SHALL NOT open a window or show a notification for this.

#### Scenario: All steps failed
- **WHEN** the station is still silent 7 seconds after the last step
- **THEN** the flyout tells the user to reconnect the station

#### Scenario: Station reconnected
- **WHEN** the user disconnects the station and connects it again, and the station answers
- **THEN** the message disappears and the system shows the state without a restart of Hopp

#### Scenario: Station answers late
- **WHEN** the station starts to answer and the user did not reconnect it
- **THEN** the message disappears

### Requirement: Diagnostic log of an outage
For each outage of an A50 station, the system SHALL log the start, the conditions at the start and the end. It SHALL also log each recovery step with its result. The number of lines SHALL NOT increase with the length of the outage.

#### Scenario: Outage begins
- **WHEN** the system finds that the station is silent
- **THEN** the log names the device path of the station
- **AND** the time since the last answer, or that there was no answer
- **AND** the time since the system opened the connection, and the time since Windows started
- **AND** the number of sent requests and the number of failed requests
- **AND** the number of other reports, and the start of the last one
- **AND** if G HUB runs

#### Scenario: Recovery step
- **WHEN** a recovery step runs
- **THEN** the log names the step and tells if it was successful
- **AND** the log contains the Windows error code if the step was not successful

#### Scenario: Outage ends
- **WHEN** the station answers again or the system does not find it anymore
- **THEN** the log names the length of the outage and the last step before its end

#### Scenario: Long outage
- **WHEN** the station stays silent for hours after the last step
- **THEN** the system adds no more lines until something changes

### Requirement: Sleep is not silence
The system SHALL NOT count time in which the PC sleeps as silence of the station.

#### Scenario: PC wakes up
- **WHEN** the PC wakes up and the station answers in less than 7 seconds
- **THEN** no outage begins and the log contains the length of the pause

#### Scenario: Station silent after the PC wakes up
- **WHEN** the station gives no answer for 7 seconds after the PC wakes up
- **THEN** an outage begins
