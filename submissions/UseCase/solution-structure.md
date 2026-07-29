# Architecture and Solution Structure (aligned to spec.md)

This document defines the architecture and project layout for the Flight Status solution. It is explicitly aligned to `spec.md`, which is the source of truth for requirements, business rules, validation, normalization, and acceptance criteria.

Key constraints enforced from the spec:
- Providers are deterministic stubs (no external calls).
- Provider abstraction and dependency injection are mandatory.
- Normalization rules and provider-selection logic are implemented in the Application layer and covered by unit tests.
- The API returns a predictable response shape even when providers fail.

---

## Recommended top-level layout

```text
FlightStatusSolution/
  README.md
  spec.md
  prompts.md
  reflection.md
  docs/
    architecture.md        # this file: focused + actionable
    api-contract.md        # canonical request/response examples
  src/
    FlightStatus.Api/      # Minimal API (entry point)
    FlightStatus.Application/ # Orchestration + use-cases
    FlightStatus.Domain/   # Entities, enums, interfaces
    FlightStatus.Infrastructure/ # Provider stubs, logging
    FlightStatus.WebUI/    # Lightweight frontend (optional)
  tests/
    FlightStatus.UnitTests/
```

---

## Principal responsibilities (short)

- `FlightStatus.Api`:
  - Minimal API endpoint `GET /flights/status`.
  - Validate request, call application use-case, return `FlightStatusResult`.
  - Map spec validation rules to HTTP 400 responses.

- `FlightStatus.Application`:
  - Orchestrates provider calls via the provider abstraction.
  - Applies business rules from `spec.md` (selection by lastUpdatedUtc, fallback behavior).
  - Performs normalization into `UnifiedFlightStatus` and assembles `FlightStatusResult`.
  - Exposes testable methods for normalization and selection logic.

- `FlightStatus.Domain`:
  - Defines `UnifiedFlightStatus` enum, domain entities, DTO contracts, and the provider interface contract.
  - Contains no infrastructure code; only abstractions.

- `FlightStatus.Infrastructure`:
  - Implements `IFlightStatusProvider` for `AeroTrackProvider` and `QuickFlightProvider` as deterministic stubs.
  - Implements logging adapters used by the Application layer.

- `FlightStatus.WebUI` (optional for challenge):
  - Small SPA or static page that calls the API and renders the result card with color-coding.

---

## Core design decisions (mapped to spec)

- Provider abstraction: define `IFlightStatusProvider` in Domain with a method `Task<ProviderResult> GetStatus(string flightNumber, DateOnly date)` and a `ProviderName` property.
- Application orchestrator: implement `FlightStatusService` in Application that:
  - asks all registered `IFlightStatusProvider` instances for data in parallel,
  - converts raw provider responses to `ProviderResult` (isUsable flag, lastUpdatedUtc normalization),
  - applies selection logic (choose latest `lastUpdatedUtc` among usable results),
  - returns unified `FlightStatusResult` including AeroTrack-only fields when present.
- Normalization: a dedicated Normalizer component/service with deterministic rules mapping provider rawStatus -> `UnifiedFlightStatus`.
- Validation: the API should enforce flightNumber non-empty and date in `yyyy-MM-dd`; invalid requests return `400` with a clear error message.
- Logging: log provider failures, normalization decisions, and selection/fallback outcomes at appropriate levels.

---

## Testing and traceability

- Unit tests:
  - Normalizer: verify mapping of provider values to `UnifiedFlightStatus`.
  - Selection: verify behavior when both providers usable (select later timestamp), when one usable, when none usable.
  - API validation: verify 400 responses.

- Integration-style tests (lightweight): run the orchestrator with provider stubs to assert full `FlightStatusResult` shapes.

All tests must reference acceptance criteria from `spec.md` and be runnable from the repository root.

---

## Implementation order (practical)

1. Create `FlightStatus.Domain` with enums, DTOs, and `IFlightStatusProvider`.
2. Implement `FlightStatus.Infrastructure` provider stubs.
3. Implement `FlightStatus.Application` orchestrator, normalizer, and service methods.
4. Add `FlightStatus.Api` Minimal API endpoint wiring DI and request validation.
5. Add unit tests and execution scripts.
6. Add `FlightStatus.WebUI` (if desired) and docs (`docs/api-contract.md`).

---

## Notes

- Treat `spec.md` as the single source of truth for business rules, normalization, and acceptance criteria.
- Keep implementation minimal and test-first: write tests that express `spec.md` acceptance criteria before adding production code (document-driven development).


