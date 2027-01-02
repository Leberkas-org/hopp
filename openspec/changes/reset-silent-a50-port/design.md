# Design

## Context

See proposal.md for motivation. On a PC with an A50, `IOCTL_USB_HUB_CYCLE_PORT` was successful with admin rights and failed with error 31 without them.

## Goals / Non-Goals

**Goals:**
- No question for admin rights without an action of the user.
- No program with admin rights that runs all the time.

**Non-Goals:**
- A Windows service.
- The reset for a user without an administrator account. The task gets admin rights only from the account that runs it.
- The reset for the Nova Pro Wireless.

## Decisions

**A scheduled task without a trigger.** It runs as the user with the highest rights, so that Hopp can start it without a question. It has no trigger, so that it never starts by itself. Alternative: a service, which runs all the time with more rights.

**A copy of `Hopp.exe` in `C:\Program Files`.** Each program of the user can change the files in `%LOCALAPPDATA%\HoppApp`. With a task that starts from there, such a program could get admin rights. Only administrators can change the copy. Alternative: a small second program, which needs its own build and more packaging. The copy uses about 28 MB.

**Updates do not change the copy.** An update would need admin rights again. Thus the argument `--reset-station` must keep its meaning.

**The copy is the setting.** The switch shows if the copy exists. Hopp writes the copy last and deletes it first, thus an incomplete installation shows as off.

**One reset until the station answers.** The reset ends the outage, because the station disappears for a short time. If the station is still silent after that, a new outage begins. Without this limit, Hopp would reset the port again and again.

**The reset comes after the steps without admin rights.** They do not disturb the sound of the station.

## Risks / Trade-offs

- [Hopp has no signature, so Windows shows an unknown publisher] → the switch is optional and its tooltip tells why Windows asks.
- [The user refuses the question during the removal, or does not answer in 25 seconds] → the task and the copy stay, but nothing starts them.
- [Other programs of the user can start the task too] → it only resets the port of the A50 station and accepts no input.
