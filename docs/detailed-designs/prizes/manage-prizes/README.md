# Manage prizes

## Overview

FaithTech Raffle is a web application that runs a prize raffle at an in-person
event. The system is one deployable: an ASP.NET Core process, the `Raffle API`,
hosts minimal API endpoints under `/api`, the `EventHub` SignalR hub at
`/hub/events`, and the production build of the React SPA with fallback routing
for `/join`, `/admin`, and `/draw`. State lives in the `Raffle database`, a SQL
Server database accessed through EF Core.

This feature covers the prize table. An organizer — a volunteer or emcee —
unlocks the `/admin` route with the event PIN, then creates, updates, deletes,
and lists the prizes to be raffled. The listing shows at a glance which prizes
are still available and which are won, with the winner's name and confirmation
time.

Terms used throughout this document:

- **prize** — item to be raffled, stored as a `Prize` row
- **draw record** — `Draw` row linking a prize to its winning attendee at a confirmation time
- **won prize** — prize referenced by a draw record
- **available prize** — prize with no draw record
- **event PIN** — shared secret that unlocks the organizer surfaces for a browser session
- **organizers group** — hub group containing the PIN-verified `/admin` and `/draw` connections

A won prize accepts no update and no deletion; this preserves the draw record
(`L2-008`, `L2-009`). Every prize operation requires a valid PIN, and every
change is broadcast so all organizer devices show the same prize table.

## Description

The feature is a vertical slice from the `/admin` page to the database.

Frontend components, in the Raffle SPA:

- **`PinGate`** — wraps `AdminPage`. It blocks rendering until the event PIN
  is verified for the browser session, and stores the verified PIN in
  `sessionStorage` for `apiClient`.
- **`AdminPage`** — React route component for `/admin`. It hosts `PrizeList`
  and `PrizeForm`; its attendee panel lies outside this feature.
- **`PrizeList`** — lists prizes in creation order with status: available, or
  won with winner name and confirmation time (`L2-010`). It offers edit and
  delete actions; a delete requires one explicit confirmation step before any
  request is sent (`L2-009`).
- **`PrizeForm`** — creates a prize and edits an existing unwon prize. It
  validates the name (2–80 characters) and the optional description (at most
  200 characters) client-side before submission (`L2-007`).
- **`apiClient`** — shared fetch wrapper. It attaches the `X-Event-Pin` header
  from `sessionStorage` to each organizer call.
- **`useEventHub`** — React hook that maintains the SignalR connection to
  `/hub/events` and delivers `prizeChanged` events, so each organizer device
  shows the current prize table without refresh.

Backend components, in the Raffle API:

- **`PinEndpointFilter`** — endpoint filter applied to each organizer
  endpoint. It validates the `X-Event-Pin` header with
  `CryptographicOperations.FixedTimeEquals` and short-circuits to 401 when the
  header is missing or wrong.
- **`PrizeEndpoints`** — minimal API endpoint group. It maps
  `GET /api/prizes`, `POST /api/prizes`, `PUT /api/prizes/{id}`, and
  `DELETE /api/prizes/{id}`, all PIN-gated. It reads and writes through
  `RaffleDbContext` directly; the design has no repository or mediator layer
  (`L2-030`).
- **`Prize`** — EF Core entity: `Guid Id`, `string Name`,
  `string? Description`, `DateTimeOffset CreatedAt`.
- **`Draw`** — EF Core entity: `Guid Id`, `Guid PrizeId`, `Guid AttendeeId`,
  `DateTimeOffset ConfirmedAt`. A unique index on `Draw.PrizeId` allows at
  most one draw record per prize.
- **`RaffleDbContext`** — EF Core context over SQL Server.
- **`EventHub`** — SignalR hub. After each successful create, update, or
  delete, `PrizeEndpoints` publishes `prizeChanged` to the organizers group
  through `IHubContext<EventHub>` (`L2-018`).

Won status is derived, not stored: a prize is won when a draw record
references it. `GET /api/prizes` joins `Prize` to `Draw` and `Attendee` and
returns, in creation order: id, name, description, status, winner name (when
won), and confirmed-at (when won) (`L2-010`). `PUT /api/prizes/{id}` and
`DELETE /api/prizes/{id}` load the prize and its draw state first; when a draw
record exists, both respond 409 and change nothing (`L2-008`, `L2-009`). A
request naming a non-existent prize id receives 404 (`L2-008`). Error
responses use RFC 7807 `ProblemDetails`.

At 768 px and wider, prizes render as a table or dense list suited to
scanning. Below 768 px, rows reflow to stacked cards with no horizontal
scrolling at 320 px. Each admin control keeps a touch target of at least 44 px
in its smaller dimension (`L2-026`).

Undecided details:

- Delete confirmation mechanism: <TO SUPPLY: whether `PrizeList` uses a modal
  dialog or an inline two-step control for the single confirmation step of
  `L2-009`>.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2
requirement refines a level-1 (L1) requirement, cited by identifier. The
requirement text is copied verbatim from `docs/specs/L2.md`.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-007` | `L1-003` | An organizer shall create a prize with a name (required, 2–80 characters) and an optional description (at most 200 characters). |
| `L2-008` | `L1-003` | An organizer shall update a prize's name and description. Prizes that have been won shall not be editable. |
| `L2-009` | `L1-003` | An organizer shall delete a prize that has not been won. Won prizes shall not be deletable, preserving draw history. |
| `L2-010` | `L1-003` | Prize listings shall show each prize's status: available, or won with winner name and confirmation time. |
| `L2-026` | `L1-007` | `/admin` shall be optimized for tablet use by a walking volunteer and remain usable from 320px upward. |

## Diagrams

### System context

The organizer manages the prize table through FaithTech Raffle; the system
pushes each prize change back to every organizer device.

![C4 system context for managing prizes](diagrams/c4-context.png)

### Containers

Prize operations travel from the Raffle SPA to the PIN-gated Raffle API, which
persists them in the Raffle database and broadcasts through the hub.

![C4 container view for managing prizes](diagrams/c4-container.png)

### Components

Inside the slice, `PrizeForm` and `PrizeList` call through `apiClient` to
`PinEndpointFilter`, which admits valid requests to `PrizeEndpoints`;
the endpoints persist through `RaffleDbContext` and publish through
`EventHub`.

![C4 component view for managing prizes](diagrams/c4-component.png)

### Class structure

`PrizeEndpoints` is guarded by `PinEndpointFilter`, uses `RaffleDbContext`
directly (`L2-030`), and publishes through `EventHub`; a `Draw` links one
`Prize` to one `Attendee`, and the unique index on `Draw.PrizeId` caps each
prize at one draw record.

![Class diagram for managing prizes](diagrams/class.png)

### Behaviour — create a prize

The sequence shows the happy path plus two alternate outcomes: an invalid name
or description responding 400 (`L2-007`), and a missing or wrong PIN
responding 401 (`L2-007`). The `prizeChanged` broadcast (`L2-018`) follows the
successful insert.

![Sequence diagram for creating a prize](diagrams/sequence-create-prize.png)

### Behaviour — delete a prize

The sequence shows the confirmed delete of an available prize, and the 409
outcome for a won prize, whose draw record remains untouched (`L2-009`).

![Sequence diagram for deleting a prize](diagrams/sequence-delete-prize.png)
