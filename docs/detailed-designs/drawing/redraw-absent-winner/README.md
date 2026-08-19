# Redraw for an absent winner

## Overview

A draw on the FaithTech Raffle stage can reveal a candidate who is no longer
present at the event. This feature covers that case: the organizer draws again,
and the absent candidate leaves the drum permanently.

The terms below are local to this feature:

- **absent marking** — status change that excludes an attendee from every future draw
- **respin** — new draw for the same prize, started immediately after an absent marking

Choosing Draw again performs two steps. First, the SPA marks the revealed
candidate absent; the server sets the attendee's status to `Absent`, records no
`Draw` row, and leaves the prize unwon (`L2-015`). Second, the SPA immediately
requests a new draw for the same prize through the path designed in
`../draw-winner/`. When no eligible attendee remains, the stage shows the
pool-empty state instead of starting a draw. An absent attendee is never
selected by any later draw (`L2-028`).

The approved mock (`mocks/draw-name.html`) states the consequence next to the
action: "Draw again removes this name from the drum."

## Description

Frontend, in the Raffle SPA:

- **`DrawStage`** — offers the Draw again action in the winner state and
  orchestrates the two-step flow: mark absent, then respin.
- **`EntrantPool`** — removes the attendee when the `attendeeAbsent` event
  arrives.
- **`apiClient`** — sends both requests with the `X-Event-Pin` header.
- **`useEventHub`** — subscribes to `EventHub` and forwards `attendeeAbsent`
  to `EntrantPool`.

Backend, in the Raffle API:

- **`AttendeeEndpoints`** — minimal API endpoint group.
  `POST /api/attendees/{id}/absent` sets the attendee's status to `Absent` and
  responds 204. It responds 404 for an unknown id. No `Draw` row is written
  (`L2-015`).
- **`EventHub`** — SignalR hub at `/hub/events`. The endpoint publishes
  `attendeeAbsent` to the organizers group through `IHubContext<EventHub>`.
- **`RaffleDbContext`** — EF Core context that persists the status change,
  used directly by the endpoint group (`L2-030`).
- **`PinEndpointFilter`** — validates the `X-Event-Pin` header before the
  endpoint runs.

The respin reuses `DrawEndpoints` (`POST /api/prizes/{id}/draw`); its
behaviour, including the pool-empty 409, is designed in `../draw-winner/`.

## Requirements

The feature realizes the following level-2 (L2) requirement, which refines a
level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-015` | `L1-004` | If a revealed winner is not present, the organizer shall draw again. The absent attendee shall be marked absent, excluded from all future draws, and no award shall be recorded. |

## Diagrams

### System context

The organizer marks absent winners and draws again through FaithTech Raffle;
the absent attendee's entry is retired inside the same system.

![C4 system context for redrawing after an absent winner](diagrams/c4-context.png)

### Containers

The absent marking and the follow-up draw request both travel from the Raffle
SPA to the Raffle API, which updates the attendee row in the Raffle database
and pushes `attendeeAbsent` back over SignalR.

![C4 container view for redrawing after an absent winner](diagrams/c4-container.png)

### Components

Inside the API, `AttendeeEndpoints` records the absent marking and publishes
`attendeeAbsent` through `EventHub`, while `DrawEndpoints` serves the respin.
Inside the SPA, `DrawStage` orchestrates both calls through `apiClient`.

![C4 component view for redrawing after an absent winner](diagrams/c4-component.png)

### Class structure

`AttendeeEndpoints` updates the `Attendee` status through `RaffleDbContext` and
broadcasts through `EventHub`; `DrawStage` drives both requests through
`apiClient`.

![Class diagram for redrawing after an absent winner](diagrams/class.png)

### Behaviour — mark absent and respin

The absent marking commits and broadcasts before the respin starts. The `alt`
frame shows the pool-empty outcome, in which the stage shows the pool-empty
state instead of a new drawing animation.

![Sequence diagram for marking a winner absent and respinning](diagrams/sequence-mark-absent-and-respin.png)
