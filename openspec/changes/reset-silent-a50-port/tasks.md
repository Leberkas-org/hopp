# Tasks

## 1. Reset

- [x] 1.1 Add `StationReset` with the reset, the installation and the removal; verify the task definition with a test
- [x] 1.2 Start the reset in `StationActor` after the steps without admin rights; verify with actor tests for success, failure, one run per outage and no run without consent
- [ ] 1.3 Verify on a PC with an A50 that the switch installs the task, that Hopp can start it without a question, and that the removal leaves no files

## 2. User interface

- [x] 2.1 Add the switch to the flyout; verify with a screenshot in German and English that the text fits

## 3. Checks

- [x] 3.1 Verify that all tests pass, slopwatch finds no issues and `publish.ps1` finishes without warnings
