# Design

## Context

See proposal.md for motivation. `StationActor` polls the station every 2 seconds and starts the admin task after 7 seconds without an answer. Two details of the current code matter here:

- `OnOpen` sets the time of the last answer to now. A failed request closes and reopens the connection, so a station whose requests time out within those 7 seconds never counts as silent and never gets to a recovery step.
- Silence is measured with the wall clock. After sleep the first poll sees hours without an answer.

Nobody has recorded yet whether reopening or another route wakes a silent A50. The known cure is replugging. The development PC has no A50, so the log has to answer this in real use.

## Goals / Non-Goals

**Goals:**
- One place that decides about recovery, testable without a station.
- Enough in the log of a single outage to tell a hung station from a blocked connection.

**Non-Goals:**
- Resetting the USB port in any form, including a Windows service. Reconsider only if logs show that the steps do not help and outages are frequent.
- Recovery for the Nova Pro Wireless.
- Recovery in `--once`, which only asks once.
- Removing the old task and its folder, which needs admin rights.

## Decisions

**An outage outlives the connection.** The actor keeps the outage (start, current step, start of that step, counters) separately from the connection. Opening again does not reset it. An answer or "station not found" ends it. The silence clock likewise only restarts on an answer, when a station appears, or after sleep. Alternative: count attempts per connection as today, which fails for stations whose requests time out.

**Steps in fixed order: reopen, other route, ask the user.** Each step waits the existing 7 seconds, so the request to the user appears about 25 seconds after the silence began. A connection lost for another reason in the meantime is opened again as today, without counting as a step. After the last step polling goes on, so a late answer or a replugged station is noticed. Repeating the steps forever was rejected: it adds log lines and risk without a sign that it helps.

**Other route: `HidD_SetOutputReport`.** Normal requests go through `WriteFile`, for which Windows uses the interrupt endpoint if the station has one. `HidD_SetOutputReport` sends the same bytes over the control endpoint. `IStation` gets a second write method for it. The call blocks, so it runs on the thread pool with a time limit. From this step on the connection uses this route until it is closed; a new connection starts with the normal one, except during the same outage. After the last step requests alternate between both routes, because a station replugged in the meantime may only answer on the normal one. The request is unchanged and only reads the battery level.

**The request to the user is the reason of the unknown state.** The flyout already shows that reason and `HeadsetActor` already logs it once. During the steps the reason stays "Base station does not answer", even while the connection is being reopened, so that the flyout does not flicker. Texts:

- "The A50 station does not answer. Unplug its USB cable briefly and plug it back in."
- "Die A50-Station antwortet nicht. USB-Kabel der Station kurz abziehen und wieder einstecken."

**Sleep is recognised by a gap between polls.** If the last poll is longer ago than the silence limit, the PC was asleep or the program was stopped. The clock then starts anew and the pause is logged. Alternative: Windows power events, which need a window or a registration for the same result.

**What is logged, and why:**

| Entry | Tells |
|---|---|
| Device path, when a station appears or its path changes | whether Windows set the device up again |
| Time since Windows started, last answer or none so far | start-up problem or failure during use |
| Requests sent and failed, last error code | whether Windows still accepts requests |
| Other reports received, first 16 bytes of the last one | whether the station is alive but ignores the request |
| G HUB running | another program using the station |
| Each step with result, and length of the outage with last step | which step helped |

Counters are kept all the time but only written when an outage begins, a step runs or it ends. Repeated failures inside an outage only raise the counters. All lines of an outage start with the same word so they can be searched for. Texts follow the Windows language like the rest of the log.

**`CanReconnect` becomes `CanRecover`.** `StationReset.cs`, its parameter in `StationActor`, `ReconnectWait` and both scripts are deleted.

## Risks / Trade-offs

- [Neither step wakes the station] → the user gets a clear request, and the log shows that both steps failed.
- [The station has no interrupt endpoint for requests, then both routes are the same] → harmless, the step just does not help.
- [An answer right after a step may be a coincidence] → the log names the last step, not a cause. Several logs are needed for a conclusion.
- [Time since Windows started keeps counting across a shutdown with fast startup] → a high value does not rule out a recent start; the program start in the log gives the second reference.
- [Copies with the old task lose the USB reset] → they get the request to replug instead.
