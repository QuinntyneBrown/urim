# Harden the API

## Overview

FaithTech Raffle accepts input from attendees' phones and holds one piece of
private data per attendee: a phone number. This feature covers the defensive
posture of the API: server-side validation on every endpoint, bounded request
sizes, uniform machine-readable errors, and strict confinement of phone
numbers to the one surface that needs them.

- **ProblemDetails** — machine-readable HTTP error body defined by RFC 7807
- **validation** — server-side check that a request satisfies its presence,
  length, and format rules before any state changes
- **PII** — data that identifies a specific person, in this system the
  attendee phone number

Client-side validation exists for feedback speed only. The server re-validates
every field on every request, so a caller bypassing the SPA receives the same
rules. Error responses share one shape, and failure responses never carry
stack traces, SQL text, or internal paths.

## Description

- **Request body limit** — Kestrel `MaxRequestBodySize` set to 10 KB for the
  API. An oversized body is rejected with `413` before model binding or
  validation runs (`L2-027`).
- **`RequestValidation`** — static helper class holding the presence, length,
  and format checks for each request shape. It trims values before checking
  and returns per-field errors keyed by field name (`L2-027`). The JSON
  serializer ignores unknown fields, so unexpected properties neither fail
  nor persist (`L2-027`).
- **`ProblemResults`** — static factory producing RFC 7807 ProblemDetails
  results: `400` with per-field errors, `404` for unknown ids, `409` for
  conflicts, and a generic `500` (`L2-023`). The `type` URI scheme for
  ProblemDetails responses is <TO SUPPLY>.
- **Exception handler** — ASP.NET Core exception-handler middleware configured
  in `Program`. Any unhandled exception becomes a generic `500`
  ProblemDetails containing no stack trace, exception type, SQL text, or file
  path (`L2-023`).
- **Response DTOs** — `AttendeeAdminDto` (id, name, phone number, background,
  joined-at, status) is returned only by `GET /api/attendees`, the PIN-gated
  admin list and the single phone-bearing surface. `PoolEntryDto` and
  `WinnerCandidateDto` carry id, name, and background — never a phone number
  (`L2-022`). Hub broadcast payloads carry no phone numbers either; the
  broadcast design is in the sync-event-state feature.
- **Logging policy** — log statements reference an attendee by `Guid Id`
  only; no log statement writes `PhoneNumber`, including during entry
  submission (`L2-022`).

## Requirements

The feature realizes the following level-2 (L2) requirements. Each L2
requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-022` | `L1-006` | Phone numbers shall be exposed only to PIN-authenticated admin surfaces, and shall never appear in hub broadcasts, draw responses, public endpoints, or logs. |
| `L2-023` | `L1-006` | All API errors shall use RFC 7807 ProblemDetails. Unhandled exceptions shall never leak stack traces, SQL, or internal paths to clients. |
| `L2-027` | `L1-008` | Every API endpoint shall validate its inputs server-side regardless of client behavior, and shall bound request sizes. |

## Diagrams

### System context

The attendee submits entry data; the organizer reads the attendee list on the
PIN-gated admin surface, the only place a phone number appears.

![C4 system context for hardening the API](diagrams/c4-context.png)

### Containers

The Raffle API validates every request, bounds body sizes, answers errors as
ProblemDetails, and writes only validated values to the Raffle database.

![C4 container view for hardening the API](diagrams/c4-container.png)

### Components

The body limit guards the endpoint groups, which validate with
`RequestValidation` and answer failures through `ProblemResults`; the
exception handler produces the generic `500`.

![C4 component view for hardening the API](diagrams/c4-component.png)

### Class structure

The endpoint groups accept request records, validate them, and return DTOs;
`AttendeeAdminDto` is the only response type carrying `PhoneNumber`
(`L2-022`).

![Class diagram for hardening the API](diagrams/class.png)

### Behaviour — reject an invalid request

An oversized body is rejected before processing (`L2-027`); an invalid body
yields `400` ProblemDetails naming each field (`L2-023`), and an unhandled
exception yields the generic `500` with nothing internal leaked.

![Sequence diagram for rejecting an invalid request](diagrams/sequence-reject-invalid-request.png)
