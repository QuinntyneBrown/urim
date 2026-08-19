# Unlock organizer access

## Overview

FaithTech Raffle serves one public experience (`/join`) and two organizer
experiences (`/admin` and `/draw`). The organizer experiences change event
state — prizes, draws, attendee status — so they are gated. The system has no
user accounts; access control is one shared secret for the whole event.

- **event PIN** — shared secret that unlocks the organizer surfaces for one
  event
- **organizer surface** — route or endpoint reserved for organizers: `/admin`,
  `/draw`, and each PIN-gated `/api` endpoint
- **PIN session** — browser session in which `sessionStorage` holds a verified
  PIN
- **constant-time comparison** — equality check whose duration is independent
  of how many leading characters match

An organizer opens `/admin` or `/draw`, sees an unlock screen, and enters the
PIN once. The browser session remembers the verified PIN, so navigation
between the two organizer routes asks nothing further. The server does not
trust the client: every gated endpoint re-validates the PIN header on every
request, and failed verification attempts are throttled per client IP.

## Description

- **`PinGate`** — React component wrapping `AdminPage` and `DrawPage`. Until
  the session holds a verified PIN, it renders the unlock screen and fetches
  no organizer data (`L2-020`). After verification it renders its children.
- **`apiClient`** — shared `fetch` wrapper. Its `verifyPin` function posts to
  `/api/pin/verify` and, on success, stores the PIN in `sessionStorage`.
  Every later request carries the stored PIN in the `X-Event-Pin` header.
- **`PinEndpoints`** — minimal API group exposing `POST /api/pin/verify`, the
  one public PIN endpoint. It consults `PinAttemptLimiter` before evaluating
  anything, compares the submitted PIN with
  `CryptographicOperations.FixedTimeEquals` (`L2-020`), and answers `204`,
  `401`, or `429`.
- **`PinEndpointFilter`** — ASP.NET Core endpoint filter attached to each
  organizer endpoint group. It reads the `X-Event-Pin` header, compares it
  against the configured PIN with `CryptographicOperations.FixedTimeEquals`,
  and short-circuits to `401` when the header is absent or wrong (`L2-020`).
  Public entry endpoints carry no filter and stay reachable without a PIN.
- **`PinAttemptLimiter`** — singleton in-memory service. It records failed
  verification timestamps per client IP; after 10 failures within 5 minutes,
  further attempts inside the window receive `429` without PIN evaluation,
  and a successful validation resets the counter for that IP (`L2-021`).
- **Configuration** — the PIN value is read from an environment variable or an
  `appsettings` override; no PIN value exists in the repository (`L2-020`).
  The PIN length and character policy are <TO SUPPLY>.
- **`EventHub` organizers group** — a hub connection joins the organizers
  group by presenting the PIN, which the hub validates with the same
  constant-time comparison (`L2-020`). The group's events are designed in the
  sync-event-state feature.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2
requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-020` | `L1-006` | `/admin` and `/draw` shall require a shared event PIN before showing content. Every organizer API endpoint and the organizer hub group shall validate the PIN server-side using a constant-time comparison. The PIN shall come from configuration, never source code. |
| `L2-021` | `L1-006` | The server shall throttle failed PIN attempts to resist guessing. |

## Diagrams

### System context

The organizer unlocks the gated surfaces with the event PIN, while the
attendee reaches the public entry with no authentication.

![C4 system context for unlocking organizer access](diagrams/c4-context.png)

### Containers

The Raffle SPA gates its organizer routes with `PinGate` and sends the PIN
header through `apiClient`; the Raffle API validates the PIN against
configuration on every gated call.

![C4 container view for unlocking organizer access](diagrams/c4-container.png)

### Components

`PinEndpoints` verifies the PIN under the throttle, `PinEndpointFilter` gates
every organizer endpoint, and both read the PIN from configuration only.

![C4 component view for unlocking organizer access](diagrams/c4-component.png)

### Class structure

`PinGate` unlocks through `apiClient`; `PinEndpoints` uses
`PinAttemptLimiter`, and the three organizer endpoint groups apply
`PinEndpointFilter`.

![Class diagram for unlocking organizer access](diagrams/class.png)

### Behaviour — enter the PIN

The unlock screen posts the PIN; the server checks the throttle window
(`L2-021`), compares in constant time (`L2-020`), and either opens the gated
surfaces, answers `401`, or answers `429`.

![Sequence diagram for entering the PIN](diagrams/sequence-enter-pin.png)
