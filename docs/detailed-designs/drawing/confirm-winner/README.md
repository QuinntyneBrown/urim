# Confirm a winner

## Overview

FaithTech Raffle reveals a draw candidate on the `/draw` stage, as designed in
`../draw-winner/`. This feature covers the moment the organizer accepts that
candidate: confirming turns the candidate into the prize's winner and records
the outcome.

The terms below are local to this feature:

- **award** — recorded outcome linking one prize to one attendee at a confirmation time
- **draw history** — list on `/draw` of completed draws, ordered most recent first

Confirmation performs one state change with three visible effects. A `Draw` row
records the award. The prize counts as won, because won status derives from the
presence of a `Draw` row — the `Prize` entity carries no won flag. The
attendee's status becomes `Winner`, which removes them from the drum. A winner
leaves the drum permanently, so an attendee wins at most one prize (`L2-028`).

After a successful confirmation the stage auto-selects the next unwon prize and
returns to idle, and every connected organizer view learns of the award in real
time. One award per prize is enforced by the database, not by application
checks alone: a unique index on `Draw.PrizeId` makes a second confirmation for
the same prize fail (`L2-029`).

## Description

Frontend, in the Raffle SPA:

- **`DrawStage`** — offers the Confirm winner action in the winner state. On
  success it auto-selects the next unwon prize and returns to idle (`L2-014`);
  when no unwon prize remains it shows the completed state (`L2-011`).
- **`DrawHistory`** — renders completed draws with prize name, winner name, and
  confirmation time, most recent first. It prepends a new entry when the
  `winnerConfirmed` event arrives, without a refresh (`L2-016`).
- **`PrizeRail`** — marks the prize as won when the `winnerConfirmed` event
  arrives.
- **`apiClient`** — sends the award request with the `X-Event-Pin` header.
- **`useEventHub`** — subscribes to `EventHub` and forwards `winnerConfirmed`
  to `DrawHistory` and `PrizeRail`.

Backend, in the Raffle API:

- **`DrawEndpoints`** — minimal API endpoint group.
  `POST /api/prizes/{id}/award` accepts an `AwardRequest` naming the
  `AttendeeId`. It verifies the attendee is still `Active`, creates the `Draw`
  row, sets the attendee's status to `Winner`, and saves both in one unit of
  work (`L2-014`). It responds 409 when the prize is already won or the
  attendee is not eligible. `GET /api/draws` returns the history, most recent
  first (`L2-016`).
- **`EventHub`** — SignalR hub at `/hub/events`. The endpoint publishes
  `winnerConfirmed` to the organizers group through `IHubContext<EventHub>`.
- **`Draw`** — entity with `Id`, `PrizeId`, `AttendeeId`, and `ConfirmedAt`. A
  unique index on `PrizeId` allows at most one award per prize (`L2-029`).
- **`RaffleDbContext`** — EF Core context, used directly by the endpoint group
  (`L2-030`). A unique-index violation surfaces as a `DbUpdateException`, which
  the endpoint maps to a 409 ProblemDetails response.
- **`PinEndpointFilter`** — validates the `X-Event-Pin` header before the
  endpoint runs.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2
requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-014` | `L1-004` | Confirming a winner shall record the draw, mark the prize as won, set the attendee's status to winner (removing them from the pool), and advance the UI to the next unwon prize. |
| `L2-016` | `L1-004` | The draw view shall display completed draws — prize, winner name, and confirmation time — most recent first. |
| `L2-029` | `L1-008` | State-changing operations shall be safe under concurrent use, enforced by database constraints rather than application-level checks alone. |

## Diagrams

### System context

The organizer confirms winners through FaithTech Raffle; the confirmed
attendee's entry becomes an award inside the same system.

![C4 system context for confirming a winner](diagrams/c4-context.png)

### Containers

The award request travels from the Raffle SPA to the Raffle API, which writes
the `Draw` row to the Raffle database and pushes `winnerConfirmed` back over
SignalR.

![C4 container view for confirming a winner](diagrams/c4-container.png)

### Components

Inside the API, `DrawEndpoints` writes the award through `RaffleDbContext` and
publishes `winnerConfirmed` through `EventHub`. Inside the SPA, `useEventHub`
forwards the event to `DrawHistory` and `PrizeRail`.

![C4 component view for confirming a winner](diagrams/c4-component.png)

### Class structure

`Draw` links one `Prize` to one `Attendee`, and the unique index on its
`PrizeId` carries the one-award-per-prize rule (`L2-029`). `DrawEndpoints`
accepts an `AwardRequest` and broadcasts through `EventHub`.

![Class diagram for confirming a winner](diagrams/class.png)

### Behaviour — confirm a winner

The endpoint records the `Draw` row and the status change in one unit of work,
then broadcasts `winnerConfirmed`. The `alt` frame shows the unique-index
violation path that yields a 409.

![Sequence diagram for confirming a winner](diagrams/sequence-confirm-winner.png)
