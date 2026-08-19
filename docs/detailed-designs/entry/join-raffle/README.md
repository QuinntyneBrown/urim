# Join the raffle

## Overview

FaithTech Raffle is a web application that runs a prize raffle at an in-person
event. The system is one deployable: an ASP.NET Core process, the `Raffle API`,
hosts minimal API endpoints under `/api`, the `EventHub` SignalR hub at
`/hub/events`, and the production build of the React SPA with fallback routing
for `/join`, `/admin`, and `/draw`. State lives in the `Raffle database`, a SQL
Server database accessed through EF Core.

This feature covers how a person enters the raffle. An attendee scans the event
QR code, which opens the public `/join` route on their phone. The attendee
provides a full name, a phone number, and a professional background, then
submits. A volunteer may submit the same form on an attendee's behalf from a
tablet. A successful entry places the attendee in the drum and replaces the
form with a confirmation that shows the live entrant count.

Terms used throughout this document:

- **drum** — pool of active attendees eligible to win a prize
- **entry** — stored `Attendee` row created when a person joins the raffle
- **normalized phone number** — phone value reduced to digits, keeping at most one leading `+`
- **entrant count** — number of entries currently in the raffle
- **organizers group** — hub group containing the PIN-verified `/admin` and `/draw` connections

The normalized phone number is the identity key for entry. The system stores
the normalized value and allows at most one entry per value (`L2-004`). Phone
numbers are private data: the join flow stores them and never broadcasts them.

## Description

The feature is a vertical slice from the `/join` page to the database.

Frontend components, in the Raffle SPA:

- **`JoinPage`** — React route component for `/join`. It hosts `JoinForm` and
  swaps to `JoinConfirmation` after a successful submission. On a 409 response
  it shows the already-in-the-drum state (`L2-004`).
- **`JoinForm`** — collects name, phone number, and professional background.
  It trims values, normalizes the phone number, and validates all three fields
  client-side before any request is sent (`L2-003`).
- **`JoinConfirmation`** — addresses the attendee by name, states that they
  are in the drum, and shows the entrant count. The count updates without a
  refresh as further attendees join (`L2-005`, `L2-017`).
- **`apiClient`** — shared fetch wrapper for `/api` calls. The entry endpoints
  are public, so no `X-Event-Pin` header is attached here.
- **`useEventHub`** — React hook that maintains the SignalR connection to
  `/hub/events` and delivers `entrantCountChanged` events to subscribers.

Backend components, in the Raffle API:

- **`AttendeeEndpoints`** — minimal API endpoint group. It maps
  `POST /api/attendees` (public entry, responding 201, 400, or 409) and
  `GET /api/count` (public entrant count). It reads and writes through
  `RaffleDbContext` directly; the design has no repository or mediator layer
  (`L2-030`).
- **`PhoneNumber`** — static helper. `Normalize(string)` removes spaces,
  dashes, and parentheses, keeping digits and at most one leading `+`.
- **`Attendee`** — EF Core entity: `Guid Id`, `string Name`,
  `string PhoneNumber` (normalized), `string Background`,
  `DateTimeOffset JoinedAt`, `AttendeeStatus Status`. A new entry starts as
  `Active`.
- **`AttendeeStatus`** — enumeration of the states an attendee may hold:
  `Active`, `Absent`, `Winner`.
- **`RaffleDbContext`** — EF Core context over SQL Server. A unique index on
  `Attendee.PhoneNumber` enforces the one-entry rule under concurrent
  submissions (`L2-029`).
- **`EventHub`** — SignalR hub. After each successful entry,
  `AttendeeEndpoints` publishes through `IHubContext<EventHub>`:
  `entrantCountChanged(count)` to all connected clients, and
  `attendeeJoined(name, background)` to the organizers group (`L2-017`).
  Neither payload contains a phone number.

On `POST /api/attendees`, the endpoint trims the fields, normalizes the phone
number, and validates lengths and format server-side. A validation failure
produces 400 with an RFC 7807 `ProblemDetails` body naming each invalid field
(`L2-003`). A duplicate normalized phone number produces 409 (`L2-004`). The
unique index makes the duplicate outcome exact even when two submissions race
(`L2-029`).

The `/join` route renders single-column below 576 px, keeps each input and
button at least 44 px tall, and shows no horizontal scrolling from 320 px
upward (`L2-024`). The route opens from a QR scan with no login, cookie
consent, or interstitial step (`L2-006`). The initial JavaScript payload
required to render `/join` shall be at most 300 KB compressed (`L2-006`).

Undecided details:

- `GET /api/count` semantics: <TO SUPPLY: whether the public entrant count
  includes attendees whose status is `Absent` or `Winner`, or only `Active`
  entries>.
- Initial count on the confirmation: <TO SUPPLY: whether `JoinConfirmation`
  reads its first count from the 201 response body or from a follow-up call to
  `GET /api/count`>.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2
requirement refines a level-1 (L1) requirement, cited by identifier. The
requirement text is copied verbatim from `docs/specs/L2.md`.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-003` | `L1-002` | The `/join` experience shall collect full name (required, 2–80 characters), phone number (required, 7–15 digits after normalization, optional leading `+`), and professional background (required, 2–120 characters). Values shall be trimmed, and validation shall run on both client and server. |
| `L2-004` | `L1-002` | The system shall allow at most one entry per phone number, compared on the normalized value. |
| `L2-005` | `L1-002` | After a successful entry, the attendee shall see a confirmation that they are in the raffle, including the current entrant count. |
| `L2-006` | `L1-002` | The `/join` route shall open directly from a QR scan with no authentication and become interactive quickly on a phone. |
| `L2-017` | `L1-005` | When an attendee joins, the server shall push the updated entrant count to all connected clients, and the new entrant's name and background to organizer clients. |
| `L2-024` | `L1-007` | `/join` shall be phone-first and fully usable from 320px width upward. |
| `L2-029` | `L1-008` | State-changing operations shall be safe under concurrent use, enforced by database constraints rather than application-level checks alone. |

## Diagrams

### System context

The attendee joins through FaithTech Raffle from a personal phone; the system
pushes each new entrant and the updated count to connected organizers.

![C4 system context for joining the raffle](diagrams/c4-context.png)

### Containers

The entry travels from the Raffle SPA to the Raffle API, which persists it in
the Raffle database and broadcasts the change through the hub.

![C4 container view for joining the raffle](diagrams/c4-container.png)

### Components

Inside the slice, `JoinForm` submits through `apiClient` to
`AttendeeEndpoints`, which normalizes with `PhoneNumber`, persists through
`RaffleDbContext`, and publishes through `EventHub`.

![C4 component view for joining the raffle](diagrams/c4-component.png)

### Class structure

`AttendeeEndpoints` depends on `PhoneNumber` for normalization, uses
`RaffleDbContext` directly (`L2-030`), and publishes through `EventHub`;
`Attendee` holds an `AttendeeStatus`.

![Class diagram for joining the raffle](diagrams/class.png)

### Behaviour — submit an entry

The sequence shows the happy path plus two alternate outcomes: a server-side
validation failure responding 400 (`L2-003`), and a duplicate normalized phone
responding 409 (`L2-004`, `L2-029`). The `entrantCountChanged` and
`attendeeJoined` broadcasts (`L2-017`) follow the successful insert.

![Sequence diagram for submitting an entry](diagrams/sequence-submit-entry.png)
