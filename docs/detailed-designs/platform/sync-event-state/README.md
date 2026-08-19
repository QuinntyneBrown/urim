# Sync event state

## Overview

During the event, one organizer edits prizes on a tablet at `/admin` while
another runs the stage at `/draw`. Both views present the same event state,
and the system pushes every change so neither view needs a manual refresh.
Venue Wi-Fi drops connections, so recovery is part of the design: a client
that reconnects refetches the authoritative state instead of trusting what it
last saw.

- **broadcast** — server-initiated message pushed over the hub to connected
  clients
- **organizers group** — SignalR group holding PIN-verified connections that
  receive organizer-only events
- **resync** — REST refetch of authoritative state performed after a
  reconnect
- **drift** — divergence between a client's displayed state and the server's
  stored state caused by missed events

## Description

- **`EventHub`** — SignalR hub at `/hub/events`. It manages connections and
  the organizers group. A client joins the group by invoking
  `JoinOrganizers(pin)`; the hub validates the PIN with the same
  constant-time comparison as the endpoints (`L2-020`, designed in
  unlock-organizer-access).
- **Hub events** — all clients receive `entrantCountChanged(count)`; the
  organizers group receives `attendeeJoined`, `attendeeAbsent`,
  `prizeChanged`, and `winnerConfirmed`. No payload contains a phone number
  (`L2-022`). `entrantCountChanged` also serves the public confirmation count
  (`L2-017`, designed with attendee entry).
- **`IHubContext<EventHub>`** — injected publish channel. Each endpoint group
  publishes through it directly after a successful mutation; no event bus or
  outbox sits between (`L2-030`). Prize creation, update, and deletion
  publish `prizeChanged`; winner confirmation publishes `winnerConfirmed`;
  absent-marking publishes `attendeeAbsent` (`L2-018`). Connected organizer
  clients apply each event within 2 seconds (`L2-018`).
- **`useEventHub`** — React hook wrapping the SignalR `HubConnection`. It
  connects with automatic reconnect using the client's default backoff
  (retries at 0 s, 2 s, 10 s, and 30 s), exposes a status the pages render as
  a reconnecting indicator, rejoins the organizers group after a reconnect,
  and then calls the page's refetch callback so REST state replaces anything
  missed while disconnected (`L2-019`).
- **`apiClient` resync targets** — `GET /api/pool`, `GET /api/prizes`, and
  `GET /api/draws` return the authoritative pool, prize list, and history the
  pages render after a reconnect (`L2-019`).
- **`AdminPage` and `DrawPage`** — subscribe through `useEventHub` and apply
  each event to local state, so both organizer views stay consistent without
  refresh (`L2-018`).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2
requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-018` | `L1-005` | Prize creation, update, deletion, winner confirmation, and absent-marking shall be pushed to organizer clients so admin and draw views stay consistent. |
| `L2-019` | `L1-005` | Clients shall automatically reconnect after a dropped connection and refetch authoritative state on reconnect so missed events cannot cause drift. |

## Diagrams

### System context

The organizer both mutates event state over REST and receives pushed updates
over the hub from the same system.

![C4 system context for syncing event state](diagrams/c4-context.png)

### Containers

The Raffle SPA holds the hub connection through `useEventHub`; the Raffle API
publishes organizer events and serves the authoritative state used for
resync.

![C4 container view for syncing event state](diagrams/c4-container.png)

### Components

Endpoint groups publish through `IHubContext<EventHub>` to the organizers
group; `useEventHub` distributes events to the pages and triggers the
reconnect refetch through `apiClient`.

![C4 component view for syncing event state](diagrams/c4-component.png)

### Class structure

The endpoint groups depend on `IHubContext<EventHub>` for publishing, and the
pages depend on `useEventHub`, which owns the connection, the status, and the
refetch-on-reconnect behavior.

![Class diagram for syncing event state](diagrams/class.png)

### Behaviour — broadcast an update

A winner confirmation persists first, then publishes `winnerConfirmed` to the
organizers group; a connected admin page applies it within 2 seconds
(`L2-018`).

![Sequence diagram for broadcasting an update](diagrams/sequence-broadcast-update.png)

### Behaviour — reconnect and resync

After a dropped connection, `useEventHub` reconnects automatically, rejoins
the organizers group, and refetches the authoritative state so the view
matches the server (`L2-019`).

![Sequence diagram for reconnecting and resyncing](diagrams/sequence-reconnect-resync.png)
