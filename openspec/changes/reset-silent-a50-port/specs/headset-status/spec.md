# headset-status

## ADDED Requirements

### Requirement: Reset the USB port with consent
When the user turned the reset on and the steps without admin rights fail, the system SHALL reset the USB port of the A50 station. It SHALL do this one time until the station answers again. It SHALL NOT ask for admin rights during an outage. The system SHALL log the start of the reset and a failure.

#### Scenario: Reset permitted
- **WHEN** the reset is on and the station stays silent for 7 seconds after the last step without admin rights
- **THEN** the system resets the USB port and no question appears

#### Scenario: Reset not permitted
- **WHEN** the reset is off and the steps without admin rights fail
- **THEN** the system does not reset the USB port and asks the user to reconnect the station

#### Scenario: Reset does not help
- **WHEN** the station is still silent after the reset
- **THEN** the system does not reset the USB port again and asks the user to reconnect the station

## MODIFIED Requirements

### Requirement: Recover a silent A50 station
The system SHALL try to recover a connected but silent A50 station with usual user rights. In the first step, the system opens the connection again. In the second step, it sends the battery request through a different USB route.

The system SHALL wait 7 seconds for an answer after each step. It SHALL try each step one time per outage. An outage ends when the station answers or when the system does not find it anymore. These steps SHALL NOT need admin rights or change settings of the station.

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
