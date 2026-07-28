# Flight Status Feature Specification

## 1. Purpose of This Document

This document is the authoritative source of truth for the Flight Status solution. It defines the business problem, architectural intent, implementation contract, testing expectations, deployment expectations, and operational behavior for the solution.

This specification is intended to guide the full lifecycle of the solution from analysis through implementation, testing, deployment, and operations. It should be treated as the baseline reference for all design and implementation decisions.

---

## 2. Overview

SkyRoute requires a Flight Status capability that enables a support agent to look up a flight by flight number and date, retrieve status information from multiple flight-data providers, normalize the results into a single consistent model, and display the outcome through a simple user interface.

This specification defines the feature as a production-ready solution from a solution architect perspective. It is intentionally written as a business and technical design baseline for implementation, not as a challenge prompt.

---

## 3. Problem Statement

Support agents and customer-facing operations teams need a reliable and consistent way to determine the current operational status of a flight. In practice, flight information often arrives from multiple upstream providers with different vocabularies, timestamps, and levels of detail. Without a consistent normalization layer, the organization risks presenting conflicting or misleading information.

The Flight Status feature addresses this issue by providing a unified lookup experience that:

- accepts a flight number and date,
- queries two flight-data providers,
- normalizes provider-specific responses into a single status model,
- and presents a clear result to the user.

---

## 4. Business Context

SkyRoute is modernizing its travel operations experience and needs a lightweight but robust flight-status capability that can support internal support workflows. The feature is expected to be simple to use, resilient to provider variability, and extensible for future enhancements such as notifications, analytics, and broader integration with operational systems.

---

## 5. Goals

The primary goals of this feature are to:

- provide a dependable flight-status lookup experience,
- unify provider-specific status data into a single, understandable model,
- reduce manual interpretation of flight-status data,
- improve operational support efficiency,
- and create a clean foundation for future extension.

---

## 6. Scope

### In Scope

- A backend API endpoint for retrieving flight status.
- Integration with two deterministic stub providers.
- A provider abstraction that allows multiple implementations.
- A normalization layer that translates provider-specific statuses into a unified status model.
- A simple user interface for entering a flight search and viewing the result.
- Basic validation, error handling, logging, and testability.

### Out of Scope

- Real-time integration with external airline systems.
- Live credentials or production secrets.
- Booking, ticketing, payment, or itinerary management.
- Full operational control-room workflows.
- Advanced analytics or forecasting.

---

## 7. Assumptions

The following assumptions apply unless explicitly changed during implementation:

- The feature will use deterministic stub providers rather than live APIs.
- The lookup is for a single flight at a time.
- The input date will be supplied in yyyy-MM-dd format.
- Flight status must be normalized into a common vocabulary.
- The frontend is intended for a support-agent workflow rather than a consumer-facing portal.
- The solution will be implemented as a production-ready reference architecture for the challenge context.
- No secrets or real provider credentials will be committed to the repository.
- The implementation should remain simple and focused on the challenge scope rather than introducing unrelated platform complexity.

---

## 8. Business Rules

The system must apply the following business rules:

1. A support agent must be able to search for a flight using a flight number and a date.
2. The system must query both providers for the requested flight.
3. Each provider response must be converted into a common status representation.
4. If both providers return usable data, the result with the later lastUpdatedUtc timestamp must win.
5. If only one provider returns usable data, that result must be used.
6. If neither provider returns usable data, the system must return an Unknown result with a clear message.
7. AeroTrack-specific data such as gate, terminal, and delay reason should be surfaced when available.
8. The user interface must clearly communicate the final unified status with color coding.

---

## 9. Functional Requirements

### 8.1 Backend API

The system shall expose a GET endpoint:

- GET /flights/status?flightNumber={code}&date={yyyy-MM-dd}

The endpoint shall:

- accept flightNumber and date as required query parameters,
- validate input,
- invoke both providers through the provider abstraction,
- normalize responses,
- select the appropriate provider result,
- and return a unified FlightStatusResult.

### 8.2 Provider Abstraction

The backend shall define a provider abstraction that enables multiple flight-data providers to be used consistently.

The requirements are:

- providers must be injected through dependency injection,
- the endpoint must depend on the abstraction and not on concrete provider types,
- the abstraction must support a common contract for provider lookup.

### 8.3 Provider Implementations

The system shall include two concrete provider implementations:

- AeroTrackProvider
- QuickFlightProvider

These providers must be deterministic stub implementations and must not call real APIs.

### 8.4 Normalization

The system shall normalize provider-specific status values into a single unified enum:

- OnTime
- Delayed
- Cancelled
- Diverted
- Unknown

### 8.5 Frontend Requirements

The frontend shall provide:

- a search form with flight number input and date picker,
- a result card that renders the unified status,
- color-coded status presentation,
- AeroTrack-only fields shown when present,
- and a basic error state when the API returns an error.

### 8.6 Logging and Observability

The system shall log meaningful events for:

- request validation failures,
- provider errors,
- normalization decisions,
- and fallback behavior.

---

## 10. Non-Functional Requirements

### Reliability

- The system must handle provider failures gracefully.
- The service must always return a predictable response shape, even when providers fail.

### Performance

- The lookup workflow should be responsive for a single-flight use case.
- The solution should avoid unnecessary latency from provider orchestration.

### Maintainability

- The design must separate concerns clearly across API, application, domain, infrastructure, and presentation layers.
- Provider-specific logic must not leak into the API layer.

### Testability

- Normalization logic must be covered by automated tests.
- Provider-selection logic must be covered by automated tests.
- The solution must be straightforward to validate in a clean environment.

### Security

- No real secrets or credentials shall be committed.
- Provider access shall remain stub-based and non-production.

### Documentation

- The solution shall include setup instructions, architecture notes, assumptions, and implementation guidance.

---

## 11. Domain Model

### 10.1 Request Model

| Field | Type | Required | Description |
|---|---|---:|---|
| flightNumber | string | Yes | Flight identifier entered by the user |
| date | string | Yes | Date in yyyy-MM-dd format |

### 10.2 Provider Response Model

| Field | Type | Required | Description |
|---|---|---:|---|
| providerName | string | Yes | Provider identifier |
| rawStatus | string | No | Provider-specific status value |
| scheduledDeparture | datetime/string | No | Scheduled departure time |
| actualDeparture | datetime/string | No | Actual departure time |
| scheduledArrival | datetime/string | No | Scheduled arrival time |
| actualArrival | datetime/string | No | Actual arrival time |
| terminal | string | No | AeroTrack-only detail |
| gate | string | No | AeroTrack-only detail |
| delayReason | string | No | AeroTrack-only detail |
| lastUpdatedUtc | datetime | No | Timestamp used for provider preference |
| isUsable | bool | Yes | Indicates whether the result can be used |

### 10.3 Unified Flight Status Result

| Field | Type | Required | Description |
|---|---|---:|---|
| flightNumber | string | Yes | Requested flight number |
| date | string | Yes | Requested date |
| unifiedStatus | UnifiedFlightStatus | Yes | Normalized status |
| message | string | No | Human-readable explanation |
| scheduledDeparture | datetime/string | No | Unified scheduled departure |
| actualDeparture | datetime/string | No | Unified actual departure |
| scheduledArrival | datetime/string | No | Unified scheduled arrival |
| actualArrival | datetime/string | No | Unified actual arrival |
| terminal | string | No | Optional AeroTrack field |
| gate | string | No | Optional AeroTrack field |
| delayReason | string | No | Optional AeroTrack field |
| sourceProvider | string | No | Provider used for the selected response |
| sourceTimestamp | datetime | No | Timestamp used for provider selection |

### 10.4 Unified Status Enum

| Value | Meaning |
|---|---|
| OnTime | Departing or arriving within 15 minutes of schedule |
| Delayed | Departure or arrival pushed beyond 15 minutes |
| Cancelled | Flight will not operate |
| Diverted | Flight landed at a different airport |
| Unknown | No usable status could be determined |

---

## 12. Provider Interface Definition

The solution shall define a provider abstraction that exposes a common contract for flight-status retrieval.

### Conceptual Interface

The provider contract shall support:

- retrieving flight status for a given flight number and date,
- returning a provider-specific response object,
- exposing provider identity,
- and being consumed by the orchestration layer without direct coupling to concrete implementations.

### Provider Responsibilities

- AeroTrackProvider: returns richer status details, including gate, terminal, and delay reason where applicable.
- QuickFlightProvider: returns a lighter-weight response with less detail.

---

## 13. Validation Rules

### Request Validation

The API shall validate that:

- flightNumber is present and not blank,
- date is present and not blank,
- date follows the yyyy-MM-dd format.

If validation fails, the API shall return 400 Bad Request with a clear error message.

### Provider Validation

- Empty or malformed provider responses shall be treated as unusable.
- Missing timestamps shall not prevent fallback behavior when a provider response is otherwise usable.
- Malformed provider data shall be handled safely and logged.

---

## 14. Normalization Rules

The normalization service shall map provider-specific values into the unified enum.

### Rules

- OnTime: used when the provider indicates the flight is operating within 15 minutes of schedule.
- Delayed: used when the flight is beyond 15 minutes of schedule.
- Cancelled: used when the flight will not operate.
- Diverted: used when the flight landed at a different airport.
- Unknown: used when the provider result cannot be interpreted or is missing.

### Selection Logic

- If both providers return usable results, choose the one with the later lastUpdatedUtc timestamp.
- If only one provider returns usable data, use that result.
- If neither provider returns usable data, return Unknown with an explanatory message.

---

## 15. Error Scenarios

The system shall handle the following scenarios gracefully:

| Scenario | Expected Behavior |
|---|---|
| Missing flightNumber | Return 400 Bad Request |
| Missing date | Return 400 Bad Request |
| Invalid date format | Return 400 Bad Request |
| Provider throws exception | Log error and continue with fallback logic |
| Provider returns no usable data | Treat as unusable and continue |
| Both providers fail | Return Unknown with a clear message |
| One provider succeeds and one fails | Use the successful result |
| UI receives API error | Display a clear error state |

---

## 16. Acceptance Criteria

The feature will be accepted when all of the following are true:

1. A user can enter a flight number and date and submit a request.
2. The backend returns a unified flight-status result.
3. The system normalizes statuses into the required enum values.
4. The provider-selection logic prefers the later timestamp when both providers return usable data.
5. The system returns Unknown when no usable data is available.
6. The UI displays the result with the required color coding.
7. AeroTrack-only fields appear only when present.
8. The solution builds and runs from a clean clone using documented setup steps.
9. Unit tests cover normalization rules and provider-selection logic.
10. The submission includes the required documentation files.

---

## 17. Non-Functional Quality Goals

- The solution should be understandable for a new engineer joining the project.
- The architecture should support future change with low coupling.
- The solution should be easy to test and easy to reason about.
- The experience should remain predictable even when provider behavior deviates from expectations.

---

## 18. Lifecycle Alignment

The implementation and evaluation of this solution should align to the following lifecycle stages:

- Analyze: confirm the business problem, actors, scope, assumptions, and success criteria.
- Architect: define the layered structure, dependency injection strategy, and provider abstraction.
- Design: define the request/response models, domain contracts, normalization behavior, and validation rules.
- Develop: implement the API, provider implementations, orchestration logic, UI, and supporting services.
- Test: add automated tests for normalization rules, provider-selection logic, validation behavior, and failure handling.
- Deploy: ensure the solution can be started from a clean clone with documented setup steps.
- Operate: ensure the system logs meaningful events and handles provider failures gracefully.

These stages should be reflected in the implementation plan, documentation, and repository artifacts.

---

## 19. Summary

This feature is a compact but realistic example of a production-style domain capability. It introduces common architectural concerns such as abstraction, orchestration, normalization, validation, and resilient failure handling without overcomplicating the implementation scope.
