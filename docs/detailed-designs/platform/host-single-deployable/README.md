# Host a single deployable

## Overview

FaithTech Raffle runs a prize raffle at a live conference event. Attendees join
the raffle from their phones by scanning a QR code; organizers manage prizes at
`/admin` and draw winners on the projected `/draw` view. This feature defines
the platform those experiences stand on: one process that serves all of them.

- **single deployable** — one published build artifact whose single process
  serves the SPA, the REST API, and the SignalR hub
- **SPA fallback routing** — server behavior that returns `index.html` for any
  request matching no static file, no `/api` route, and no hub route, so
  client-side routes resolve on direct requests
- **deep link** — browser request that targets a client-side route such as
  `/draw` directly instead of the site root
- **migration** — EF Core script that creates or evolves the database schema to
  match the current entity model

One process serves the SPA, the API, and the hub from one origin, so no
cross-origin or multi-service configuration exists. The same shape satisfies
the simplicity constraints: one .NET web project, one React application, one
test project, and a fixed dependency budget.

## Description

The feature is the composition root of the system. Each part below lives in
the one .NET web project the solution allows (`L2-030`).

- **`Program`** — ASP.NET Core entry point. It registers `RaffleDbContext`,
  applies pending EF Core migrations at startup, configures static file
  serving, maps the four endpoint groups under `/api`, maps `EventHub` at
  `/hub/events`, and maps the SPA fallback route last.
- **Static file middleware** — ASP.NET Core built-in that serves the React
  production build. The SPA build output is copied into the web project's
  `wwwroot` folder at publish time.
- **SPA fallback route** — mapping that returns `index.html` for any request
  matching no static file, no `/api` route, and no hub route. The routes
  `/join`, `/admin`, and `/draw` resolve through this fallback (`L2-001`).
- **`AttendeeEndpoints`, `PrizeEndpoints`, `DrawEndpoints`, `PinEndpoints`** —
  static classes, each mapping one minimal API endpoint group under `/api`.
  Each group reads and writes through `RaffleDbContext` directly; no
  repository, mediator, or CQRS layer sits between them (`L2-030`).
- **`EventHub`** — SignalR hub mapped at `/hub/events` by the same process
  (`L2-001`). Its events are designed in the sync-event-state feature.
- **`RaffleDbContext`** — EF Core `DbContext` exposing `DbSet`s for
  `Attendee`, `Prize`, and `Draw`. Its model defines unique indexes on
  `Attendee.PhoneNumber` and `Draw.PrizeId`. Migrations generated from this
  context create and evolve the schema, and `Program` applies pending
  migrations at startup (`L2-002`).
- **Entities** — `Attendee` (`Guid Id`, `string Name`, `string PhoneNumber`
  normalized, `string Background`, `DateTimeOffset JoinedAt`,
  `AttendeeStatus Status`), the enum `AttendeeStatus` (`Active`, `Absent`,
  `Winner`), `Prize` (`Guid Id`, `string Name`, `string? Description`,
  `DateTimeOffset CreatedAt`), and `Draw` (`Guid Id`, `Guid PrizeId`,
  `Guid AttendeeId`, `DateTimeOffset ConfirmedAt`) (`L2-002`).
- **Configuration** — the connection string and the event PIN are read from
  `appsettings` or environment variables; no secret exists in the repository
  (`L2-031`).
- **Dependency budget** — backend runtime NuGet packages are limited to EF
  Core (including the SQL Server provider) and ASP.NET Core built-ins;
  frontend runtime npm packages are limited to `react`, `react-dom`,
  `react-router`, and `@microsoft/signalr`, with styling in plain CSS or CSS
  modules (`L2-031`).
- **Hosting target** — the deployment host and public URL are <TO SUPPLY>.
  The SQL Server instance location and edition are <TO SUPPLY>.

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2
requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-001` | `L1-001` | The .NET application shall host the REST API, the SignalR hub, and the production build of the React SPA from a single process. Client-side routes `/join`, `/admin`, and `/draw` shall be served by SPA fallback routing. |
| `L2-002` | `L1-001` | The system shall persist state in SQL Server via EF Core with entities for Attendees, Prizes, and Draws, created and evolved through EF Core migrations. |
| `L2-030` | `L1-009` | The solution shall contain exactly one .NET web project, one React application, and one test project — no additional class libraries, gateways, or services — and shall not introduce repository/mediator/CQRS layers over EF Core and controllers/minimal APIs. |
| `L2-031` | `L1-009` | Runtime dependencies shall be limited to an explicit budget, and all configuration shall flow through appsettings/environment variables. |

## Diagrams

### System context

Attendees and organizers reach one system, which persists all event state in
one SQL Server database (`L2-001`, `L2-002`).

![C4 system context for hosting a single deployable](diagrams/c4-context.png)

### Containers

The Raffle API process serves the Raffle SPA as static files and answers `/api`
and `/hub/events` itself; the Raffle database is the only other runtime part.

![C4 container view for hosting a single deployable](diagrams/c4-container.png)

### Components

`Program` composes the whole process: static files, the SPA fallback, the four
endpoint groups, the `EventHub` mapping, and migration-on-startup through
`RaffleDbContext`.

![C4 component view of the Program composition](diagrams/c4-component.png)

### Class structure

`Program` owns the endpoint groups and the hub mapping; the endpoint groups use
`RaffleDbContext` directly (`L2-030`), and the context exposes the three
entities with their unique indexes (`L2-002`).

![Class diagram for hosting a single deployable](diagrams/class.png)

### Behaviour — serve a deep link

A direct request to `/draw` falls through the static file middleware to the SPA
fallback, which returns `index.html` (`L2-001`); the booted SPA then calls
`/api` and negotiates the hub connection against the same process.

![Sequence diagram for serving a deep link](diagrams/sequence-serve-deep-link.png)
