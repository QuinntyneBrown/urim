# Draw a winner

## Overview

FaithTech Raffle runs a live prize raffle at an in-person event. Attendees enter
from their phones, and an organizer runs each draw from the stage view at
`/draw`, which is projected for the room. This feature covers the draw itself:
the server selects a candidate for the chosen prize, and the stage reveals that
candidate with a celebration animation.

The terms below are used throughout the drawing subsystem:

- **drum** — pool of active attendees eligible to win
- **candidate** — attendee selected by a draw and not yet confirmed as winner
- **draw stage** — ticket-shaped central region of `/draw` that moves through the idle, drawing, and winner states
- **prize rail** — panel on `/draw` that lists every prize and marks the won ones
- **renderer badge** — header pill that names the particle renderer currently active

A draw begins when the organizer presses the draw action for an unwon prize.
The server picks one attendee from the drum, uniformly at random, and returns
the candidate's name and professional background. The stage then cycles entrant
names for at least 2.5 seconds, decelerates, and settles on the candidate while
a particle celebration plays. The reveal offers two follow-on actions: Confirm
winner, designed in `../confirm-winner/`, and Draw again, designed in
`../redraw-absent-winner/`.

The page layout, the stage states, and the drawing choreography follow the
approved mock (`mocks/draw-name.html`) cited by the layout rule (`L2-011`).

## Description

The feature is a vertical slice from the `/draw` page to the database.

Frontend, in the Raffle SPA:

- **`DrawPage`** — route component for `/draw`. It composes `PrizeRail`,
  `DrawStage`, `EntrantPool`, and `DrawHistory`, and renders only after the PIN
  gate (`L2-020`) unlocks.
- **`PrizeRail`** — lists prizes in creation order and marks won prizes.
  Selecting a different unwon prize returns the stage to idle for that prize
  (`L2-011`).
- **`DrawStage`** — owns the stage state machine: idle, drawing, winner. It
  disables the draw action while drawing, and scales the winner name with
  viewport width so the reveal reads from a distance (`L2-025`).
- **`EntrantPool`** — lists drum members by name and professional background
  with a live count.
- **`DrawHistory`** — lists completed draws; its update behaviour is designed
  in `../confirm-winner/`.
- **`WebGpuFx`** — WebGPU renderer in the `fx` module. A WGSL compute pass
  simulates the particles, and an instanced render pass draws them. It plays
  ambient fireflies while idle, an inward swirl while drawing, and a confetti
  burst at reveal.
- **`Canvas2dFx`** — Canvas 2D renderer with the same choreography and fewer
  particles. The SPA selects it when `navigator.gpu` is absent or WebGPU
  initialization has not completed within 4 seconds (`L2-013`). The renderer
  badge shows which renderer is active.
- **`apiClient`** — fetch wrapper that adds the `X-Event-Pin` header to
  organizer requests.
- **`useEventHub`** — React hook that subscribes to `EventHub` events and keeps
  the entrant count live.

Backend, in the Raffle API:

- **`DrawEndpoints`** — minimal API endpoint group. `POST /api/prizes/{id}/draw`
  returns a candidate for the prize, and responds 409 with a ProblemDetails
  body when the drum is empty or the prize is already won (`L2-012`).
- **`PinEndpointFilter`** — endpoint filter that validates the `X-Event-Pin`
  header using `CryptographicOperations.FixedTimeEquals`.
- **`WinnerSelector`** — static class whose `Pick(IReadOnlyList<Attendee>)`
  method selects one attendee using `RandomNumberGenerator.GetInt32`, which is
  free of modulo bias (`L2-028`).
- **`RaffleDbContext`** — EF Core context used directly by the endpoint group,
  with no repository or mediator layer between them (`L2-030`).
- **`Attendee`**, **`AttendeeStatus`**, **`Prize`** — persistence entities.
  Eligibility means `Status` equals `Active`; attendees marked `Absent` or
  `Winner` are never candidates (`L2-028`).
- **`DrawCandidate`** — response record carrying `Id`, `Name`, and `Background`
  only. No phone number leaves the draw endpoint (`L2-012`).

The ProblemDetails `type` URI that identifies the pool-empty error is
<TO SUPPLY>.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2
requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-011` | `L1-004` | The `/draw` experience shall present a prize selector, a central draw stage, the entrant pool with count, and the draw history, following the approved mock (`mocks/draw-name.html`). The stage shall move through three states: idle, drawing, and winner revealed. |
| `L2-012` | `L1-004` | Winner selection shall happen on the server. A draw request for a prize shall return a candidate selected from eligible attendees (status active) using a cryptographically secure random source. |
| `L2-013` | `L1-004` | The drawing state shall run a name-cycling animation of at least 2.5 seconds that decelerates into the winner reveal, accompanied by a WebGPU particle celebration. A Canvas 2D implementation shall be used when WebGPU is unavailable or fails to initialize within 4 seconds, and reduced-motion preferences shall be honored. |
| `L2-025` | `L1-007` | `/draw` shall be optimized for projected screens and tablets while remaining usable on phones. |
| `L2-028` | `L1-008` | Selection shall be uniformly random over eligible attendees, and an attendee shall win at most one prize. |

## Diagrams

### System context

The organizer draws winners through FaithTech Raffle, and attendees hold
entries in the same system. No external system takes part in a draw.

![C4 system context for drawing a winner](diagrams/c4-context.png)

### Containers

The draw request travels from the Raffle SPA to the Raffle API over HTTPS with
the `X-Event-Pin` header, and the API reads the pool from the Raffle database.
The same API process pushes live updates back to the SPA over SignalR.

![C4 container view for drawing a winner](diagrams/c4-container.png)

### Components

Inside the SPA, `DrawStage` drives the `fx` renderers and requests the draw
through `apiClient`. Inside the API, `PinEndpointFilter` guards
`DrawEndpoints`, which queries the pool through `RaffleDbContext` and picks the
candidate with `WinnerSelector`.

![C4 component view for drawing a winner](diagrams/c4-component.png)

### Class structure

`DrawEndpoints` reads the eligible pool, calls `WinnerSelector.Pick`, and
returns a `DrawCandidate`. In the SPA, `DrawStage` drives an `FxRenderer`,
realized by `WebGpuFx` and `Canvas2dFx`.

![Class diagram for drawing a winner](diagrams/class.png)

### Behaviour — run a draw

The server selects the candidate before any animation starts; the stage then
cycles names for at least 2.5 seconds and reveals. The `alt` frames cover the
empty-pool 409 and the reduced-motion reveal.

![Sequence diagram for running a draw](diagrams/sequence-run-draw.png)
