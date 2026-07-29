# Phase 3 Low-Level Design (LLD)

## Purpose

This document provides the implementation-ready low-level design for the Flight Status feature. It is derived strictly from the business and technical requirements in [spec.md](spec.md) and is intended to serve as the design base for the API, application orchestration, normalization logic, provider abstraction, and UI implementation.

This LLD is intentionally documentation-only. It does not include any C# implementation code.

---

## 1. Design Objective

The solution must allow a support agent to:

- enter a flight number and date,
- query two deterministic provider stubs,
- normalize both provider responses into a common status model,
- and present one unified result in a simple user interface.

The design must remain aligned to the following source-of-truth requirements from [spec.md](spec.md):

- backend endpoint: GET /flights/status?flightNumber={code}&date={yyyy-MM-dd}
- two providers: AeroTrack and QuickFlight
- provider abstraction through dependency injection
- normalization into UnifiedFlightStatus
- provider-selection by later lastUpdatedUtc timestamp when both are usable
- fallback to Unknown when neither result is usable
- UI with result card, color coding, and AeroTrack-only fields when available

---

## 2. Architectural Overview

### 2.1 High-level layers

The solution should be organized into the following layers:

1. Presentation Layer
   - Search form for flight number and date
   - Result panel for unified status
   - Error state handling
   - Optional loading state during request execution

2. API Layer
   - HTTP endpoint for flight lookup
   - Request validation and error mapping
   - Response shaping into a predictable contract

3. Application Layer
   - Orchestrates provider calls
   - Applies selection and fallback rules
   - Performs normalization into a unified model
   - Produces the final FlightStatusResult

4. Domain Layer
   - Defines request and response contracts
   - Defines provider abstraction and provider result contract
   - Defines the unified status enum

5. Infrastructure Layer
   - Implements deterministic provider stubs for AeroTrack and QuickFlight
   - Handles logging and provider failure observability

### 2.2 Dependency direction

Dependencies should flow from the API layer toward the application layer, then domain layer, and finally infrastructure implementations. The API should not depend on concrete provider classes directly.

---

## 3. Domain Contracts

The following contracts are the shared design language for the implementation.

### 3.1 Request contract

Field definitions:

- flightNumber: required string, non-empty
- date: required string in yyyy-MM-dd format

Business intent:

- The API accepts a single-flight lookup request.
- Validation is performed before provider orchestration begins.

### 3.2 Provider response contract

The provider abstraction should return a provider result containing:

- providerName: identifier of the provider
- rawStatus: provider-specific status value, optional
- scheduledDeparture: optional date/time value
- actualDeparture: optional date/time value
- scheduledArrival: optional date/time value
- actualArrival: optional date/time value
- terminal: optional AeroTrack-only field
- gate: optional AeroTrack-only field
- delayReason: optional AeroTrack-only field
- lastUpdatedUtc: optional timestamp used for provider selection
- isUsable: boolean flag indicating whether the provider response can be used

Implementation note:

- Empty, malformed, or unusable provider responses should be treated as unusable and logged.
- Missing timestamps should not block fallback behavior if the rest of the result is usable.

### 3.3 Unified result contract

The final API response should include:

- flightNumber
- date
- unifiedStatus
- message
- scheduledDeparture
- actualDeparture
- scheduledArrival
- actualArrival
- terminal
- gate
- delayReason
- sourceProvider
- sourceTimestamp

The unified response must always use a predictable shape, even when all providers fail.

### 3.4 Unified status enum

The normalized status vocabulary must be:

- OnTime
- Delayed
- Cancelled
- Diverted
- Unknown

### 3.5 Canonical data contracts and examples

The implementation should use the following canonical contracts as the shared API and domain design language. These definitions are aligned to the specification and are intended to be the contract baseline for the backend, orchestration layer, tests, and UI payload handling.

#### 3.5.1 C# DTOs and interfaces

```csharp
// Request DTO (API surface)
public sealed class FlightStatusRequest
{
    public string FlightNumber { get; init; } = null!; // required, non-empty
    public DateOnly Date { get; init; }                // required, parsed from yyyy-MM-dd
}

// ProviderResult (returned by IFlightStatusProvider implementations)
public sealed class ProviderResult
{
    public string ProviderName { get; init; } = null!;          // required
    public string? RawStatus { get; init; }                     // optional
    public DateTime? ScheduledDepartureUtc { get; init; }       // optional
    public DateTime? ActualDepartureUtc { get; init; }           // optional
    public DateTime? ScheduledArrivalUtc { get; init; }         // optional
    public DateTime? ActualArrivalUtc { get; init; }            // optional
    public string? Terminal { get; init; }                      // AeroTrack-only
    public string? Gate { get; init; }                          // AeroTrack-only
    public string? DelayReason { get; init; }                   // AeroTrack-only
    public DateTime? LastUpdatedUtc { get; init; }              // optional
    public bool IsUsable { get; init; }                         // required per spec
}

// Unified API response DTO
public sealed class FlightStatusResult
{
    public string FlightNumber { get; init; } = null!;
    public DateOnly Date { get; init; }
    public UnifiedFlightStatus UnifiedStatus { get; init; }
    public string? Message { get; init; }
    public DateTime? ScheduledDepartureUtc { get; init; }
    public DateTime? ActualDepartureUtc { get; init; }
    public DateTime? ScheduledArrivalUtc { get; init; }
    public DateTime? ActualArrivalUtc { get; init; }
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }
    public string? SourceProvider { get; init; }
    public DateTime? SourceTimestampUtc { get; init; }
}

public enum UnifiedFlightStatus { OnTime, Delayed, Cancelled, Diverted, Unknown }

// Provider abstraction
public interface IFlightStatusProvider
{
    string ProviderName { get; }
    Task<ProviderResult> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct = default);
}

// Normalizer contract
public interface INormalizer
{
    UnifiedFlightStatus Normalize(string? rawStatus, ProviderResult providerResult);
}
```

#### 3.5.2 Canonical JSON examples

##### Sample request

```json
{
  "flightNumber": "SR123",
  "date": "2026-07-28"
}
```

##### AeroTrack-rich provider response

```json
{
  "providerName": "AeroTrack",
  "rawStatus": "DELAYED",
  "scheduledDepartureUtc": "2026-07-28T12:00:00Z",
  "actualDepartureUtc": "2026-07-28T12:35:00Z",
  "scheduledArrivalUtc": "2026-07-28T15:00:00Z",
  "actualArrivalUtc": "2026-07-28T15:30:00Z",
  "terminal": "T2",
  "gate": "A12",
  "delayReason": "ATC restrictions",
  "lastUpdatedUtc": "2026-07-28T12:40:00Z",
  "isUsable": true
}
```

##### QuickFlight-light provider response

```json
{
  "providerName": "QuickFlight",
  "rawStatus": "ON_SCHEDULE",
  "scheduledDepartureUtc": "2026-07-28T12:00:00Z",
  "scheduledArrivalUtc": "2026-07-28T15:00:00Z",
  "lastUpdatedUtc": "2026-07-28T12:20:00Z",
  "isUsable": true
}
```

##### Unified API response when AeroTrack wins

```json
{
  "flightNumber": "SR123",
  "date": "2026-07-28",
  "unifiedStatus": "Delayed",
  "message": "AeroTrack data selected (later update).",
  "scheduledDepartureUtc": "2026-07-28T12:00:00Z",
  "actualDepartureUtc": "2026-07-28T12:35:00Z",
  "scheduledArrivalUtc": "2026-07-28T15:00:00Z",
  "actualArrivalUtc": "2026-07-28T15:30:00Z",
  "terminal": "T2",
  "gate": "A12",
  "delayReason": "ATC restrictions",
  "sourceProvider": "AeroTrack",
  "sourceTimestampUtc": "2026-07-28T12:40:00Z"
}
```

##### Unified API response when QuickFlight wins

```json
{
  "flightNumber": "SR123",
  "date": "2026-07-28",
  "unifiedStatus": "OnTime",
  "message": "QuickFlight data selected.",
  "scheduledDepartureUtc": "2026-07-28T12:00:00Z",
  "scheduledArrivalUtc": "2026-07-28T15:00:00Z",
  "sourceProvider": "QuickFlight",
  "sourceTimestampUtc": "2026-07-28T12:20:00Z"
}
```

##### Unified API response when no provider is usable

```json
{
  "flightNumber": "SR123",
  "date": "2026-07-28",
  "unifiedStatus": "Unknown",
  "message": "No usable provider data available.",
  "sourceProvider": null,
  "sourceTimestampUtc": null
}
```

#### 3.5.3 Contract notes

- All timestamps should use UTC and ISO-8601 formatting.
- The provider stubs should return the above shapes, or equivalent object structures, while preserving the same semantic fields.
- The final API response must remain predictable even when providers fail or return unusable data.

---

## 4. Provider Abstraction Design

### 4.1 Contract responsibility

The provider abstraction must expose a common interface for retrieving flight status for a given flight number and date. The interface must allow the orchestration layer to remain independent from concrete provider implementations.

### 4.2 Provider responsibilities

- AeroTrackProvider
  - returns richer data with optional gate, terminal, and delayReason
  - supports a provider-specific vocabulary and fuller status detail

- QuickFlightProvider
  - returns lighter-weight data with fewer optional fields
  - provides a deterministic minimal response model

### 4.3 Injection model

The API layer should depend on the abstraction and receive providers through dependency injection. Concrete providers should be registered in the composition root of the solution.

### 4.4 Failure behavior

Each provider implementation must be resilient to invalid or missing data. Provider exceptions should not stop the full workflow. Instead, the orchestration layer should log the failure and continue with other providers.

---

## 5. Normalization Design

### 5.1 Normalization purpose

The normalization layer translates provider-specific raw status values into the unified status enum.

### 5.2 Normalization rules

The design should apply the following mapping logic:

- OnTime
  - used when the provider indicates the flight is operating within 15 minutes of schedule
  - examples: on schedule, on_time, within_window

- Delayed
  - used when the departure or arrival is beyond 15 minutes of schedule
  - examples: delayed, late, behind_schedule

- Cancelled
  - used when the flight will not operate
  - examples: cancelled, canceled, not_operating

- Diverted
  - used when the flight landed at a different airport
  - examples: diverted, rerouted

- Unknown
  - used when the provider result is missing, malformed, or cannot be interpreted

### 5.3 Normalization decision handling

Normalization should be deterministic and side-effect free. It should not make business decisions beyond mapping the supplied status to the unified vocabulary. The orchestration layer remains responsible for provider selection and fallback behavior.

---

## 6. Provider Selection and Fallback Logic

### 6.1 Selection rules

The orchestration layer must evaluate both providers according to the specification:

1. If both providers return usable results, select the one with the later lastUpdatedUtc timestamp.
2. If only one provider returns usable data, use that provider result.
3. If neither provider returns usable data, return a final result with UnifiedFlightStatus = Unknown and a clear explanatory message.

### 6.2 Selection output requirements

The winning result should determine:

- unifiedStatus
- message
- sourceProvider
- sourceTimestamp
- data fields (scheduled/actual times and AeroTrack-only fields when present)

### 6.3 Fallback and logging

When a provider fails or returns unusable data:

- the system should continue to evaluate the other provider,
- log the event at an appropriate level,
- and produce a predictable final response.

---

## 7. API Design

### 7.1 Endpoint

Endpoint:

- GET /flights/status?flightNumber={code}&date={yyyy-MM-dd}

### 7.2 Request validation

The API must validate the following before calling providers:

- flightNumber must be present and not blank
- date must be present and not blank
- date must match the yyyy-MM-dd format

If validation fails, the API should return HTTP 400 Bad Request with a clear message.

### 7.3 Success response shape

On success, the API should return:

- HTTP 200 OK
- a unified FlightStatusResult object with the selected provider’s data and normalized status

### 7.4 Error response shape

For invalid input:

- HTTP 400 Bad Request

For unexpected internal failures:

- the API should return a safe, predictable error payload rather than exposing raw stack traces

### 7.5 Example request payload

Example request values:

- flightNumber: SR123
- date: 2026-07-28

### 7.6 Example response variants

Successful response when AeroTrack is selected:

- unifiedStatus: Delayed
- sourceProvider: AeroTrack
- includes AeroTrack-only fields when present

Successful response when QuickFlight is selected:

- unifiedStatus: OnTime
- sourceProvider: QuickFlight
- includes only fields available from QuickFlight

Failure fallback response when neither provider is usable:

- unifiedStatus: Unknown
- message: No usable provider data available.

---

## 8. UI Design

### 8.1 Purpose of the UI

The UI should be a lightweight support-agent interface that enables a flight lookup and communicates the final unified status clearly and quickly.

### 8.2 Page structure

The UI should contain:

1. Header or title area
   - identifies the feature as Flight Status Lookup

2. Search form
   - flight number input
   - date picker
   - submit button

3. Result area
   - a result card that shows the final unified status
   - color coding based on status
   - supporting details such as scheduled and actual times
   - AeroTrack-only fields when present

4. Error state panel
   - shown when the API returns an error or validation fails

### 8.3 State model

The UI should support at least the following states:

- idle
- loading
- success
- error

### 8.4 Visual behavior

Status color mapping:

- Green: OnTime
- Amber: Delayed
- Red: Cancelled or Diverted
- Grey: Unknown

### 8.5 Conditional field rendering

The UI must render AeroTrack-only fields only when they are present in the response. The fields should be hidden when absent.

### 8.6 User experience requirements

The UI must clearly communicate:

- the selected unified status,
- any human-readable message,
- the provider that won the selection,
- and any available operational details.

### 8.7 Accessibility and simplicity

The interface should be simple, readable, and suitable for a support workflow rather than a consumer-facing portal.

---

## 9. Request Flow and Sequence Design

### 9.1 Happy path with both providers usable

1. User submits flight number and date.
2. API validates the request.
3. Application orchestrator invokes both providers.
4. Both providers return usable results.
5. Orchestrator compares lastUpdatedUtc values.
6. The later timestamp wins.
7. The winning provider result is normalized and returned through the unified result contract.

### 9.2 Happy path with one provider usable

1. User submits request.
2. API validates input.
3. Application orchestrator calls both providers.
4. One provider fails or returns unusable data.
5. The other provider result is used.
6. The unified response is returned.

### 9.3 Fallback to Unknown

1. User submits request.
2. API validates input.
3. Both providers fail or return unusable data.
4. Orchestrator returns an Unknown result with a message explaining the issue.

### 9.4 Validation failure path

1. User submits a request with missing or invalid values.
2. API validation fails.
3. API returns HTTP 400 with a clear error message.
4. UI displays the error state.

---

## 10. Logging and Observability Design

The implementation should log meaningful events for:

- validation failures,
- provider exceptions,
- unusable provider responses,
- normalization decisions,
- selection outcome and fallback behavior.

Logging goals:

- make debugging easier,
- allow provider issues to be traced,
- and ensure service behavior stays predictable under failure conditions.

---

## 11. Testing Design

### 11.1 Unit test focus areas

The design should be testable through the following unit tests:

- normalization mapping tests for AeroTrack and QuickFlight values
- provider-selection tests for:
  - both providers usable and later timestamp wins
  - one usable and one unusable
  - none usable returns Unknown
- validation tests for missing flight number and invalid date format

### 11.2 Test intent

Tests should express the acceptance criteria from [spec.md](spec.md) and should be implemented before production behavior is added.

---

## 12. Implementation Notes and Constraints

The implementation should remain simple and focused on the challenge scope. The design deliberately avoids:

- real external APIs,
- real credentials,
- complex enterprise workflows,
- and unrelated platform concerns.

The solution should stay deterministic, understandable, and easy to test.

---

## 13. Recommended Technology Stack

The specification does not mandate a specific implementation framework, so the design should use a practical, enterprise-aligned stack that remains simple enough for the challenge scope.

### 13.1 Backend

- .NET 8 with ASP.NET Core Minimal API
- Dependency Injection for provider registration
- Nullable reference types enabled
- Structured logging through ILogger
- Async/await patterns for provider orchestration

### 13.2 Frontend

- Lightweight web UI for the support-agent workflow
- Recommended choice: Angular for a structured single-page experience
- The UI should call the backend endpoint through a simple API service layer

### 13.3 Testing

- xUnit for unit and integration-style tests
- Test projects separated by responsibility where practical

### 13.4 Logging and observability

- Structured logging with contextual fields such as flightNumber, date, providerName, resultStatus, and requestId
- Log warnings and errors for validation issues, provider failures, normalization behavior, and fallback outcomes

---

## 14. Provider Data Source Strategy

To keep the implementation deterministic, realistic, and easy to test, the providers should not call live services. Instead, each provider should read provider-specific fixture data from local JSON files.

### 14.1 Design intent

- Provider data is deterministic and version-controlled.
- The same input flight number and date should produce the same response.
- The implementation remains easy to inspect and test without external dependencies.

### 14.2 File-based fixture approach

Each provider should have a dedicated JSON file containing a small set of representative records.

Suggested structure:

- infrastructure/data/aerotrack.json
- infrastructure/data/quickflight.json

Each JSON file should contain an array of records keyed by flight number and date, or a simple list of provider response objects with matching lookup criteria.

### 14.3 Fixture structure

A provider fixture should contain the semantic fields required by the provider contract, including:

- providerName
- rawStatus
- scheduledDepartureUtc
- actualDepartureUtc
- scheduledArrivalUtc
- actualArrivalUtc
- terminal
- gate
- delayReason
- lastUpdatedUtc
- isUsable

Additional metadata may be included only if it does not introduce behavior beyond the specification.

### 14.4 Deterministic lookup rules

The provider implementation should follow these rules when reading fixture data:

1. Match by flight number and date.
2. If a matching record exists, return that provider response.
3. If no matching record exists, return an unusable result or a controlled fallback response.
4. When the provider throws or cannot read the fixture file, log the error and return an unusable result so the orchestration layer can continue.

### 14.5 Why this is appropriate

This approach satisfies the spec requirements for deterministic stub providers while also supporting realistic test data, easier debugging, and future extensibility without introducing live API dependencies.

---

## 15. Design Summary

This LLD defines the technical base for implementing the feature in a way that is consistent with [spec.md](spec.md). It covers:

- the API contract and validation behavior,
- the provider abstraction and deterministic stub strategy,
- normalization and provider-selection rules,
- the unified response model,
- the UI design and result rendering behavior,
- and the test strategy required for acceptance.

It is intended to be the bridge between business requirements and implementation work for Phase 4 and beyond.
