# installation

## MODIFIED Requirements

### Requirement: Uninstall
The user SHALL be able to remove the system, and its start with Windows, through the Windows app settings.

#### Scenario: Uninstalled
- **WHEN** the user uninstalls Hopp
- **THEN** the program stops, its program files are gone and Windows does not start it at sign-in

#### Scenario: Uninstalled with the reset on
- **WHEN** the user uninstalls Hopp, the reset for the A50 station is on and the user agrees to the question of Windows
- **THEN** the scheduled task and the copy in the program folder are gone too

#### Scenario: Removal refused
- **WHEN** the user uninstalls Hopp and refuses the question of Windows
- **THEN** Hopp is gone, and nothing starts the task that stays
