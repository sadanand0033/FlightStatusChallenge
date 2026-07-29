# Prompts Log

This file records reusable prompts and the Document-Driven Development (DDD) workflow we will follow. Each phase includes a concrete prompt you can reuse to reproduce or re-run that phase.

## Phase 1 - Analysis (completed)
- Prompt: "Analyze the Flight Status challenge using `spec.md` as the source of truth. Clarify the business problem, actors, assumptions, scope, constraints, business rules, and success criteria. Produce a concise, challenge-aligned analysis that can be used as the basis for architecture and design."
- Outcome: Core feature requirements, evaluation expectations, and a starting point were captured in `spec.md`.

## Phase 2 - Architecture (in-progress)
- Prompt: "Design the solution architecture aligned to `spec.md`. Define project layout, layering, dependency directions, the provider abstraction, normalization boundaries, validation responsibilities, and test boundaries. Keep the design minimal and directly traceable to acceptance criteria in `spec.md`."
- Outcome: Update `solution-structure.md` to explicitly reference `spec.md` and the decisions it mandates.

## Phase 3 - Design (document-driven)
- Prompt: "Define the concrete data contracts and interfaces required by `spec.md`: request/response DTOs, `UnifiedFlightStatus` enum, `ProviderResult` shape, and `IFlightStatusProvider` interface. Produce `docs/api-contract.md` with examples and failing unit tests that express acceptance criteria."
- DDD expectation: write failing tests that express acceptance criteria before implementing behavior.

### Phase-3 exact prompt (for execution and capture)

"Using `spec.md` as the single source of truth, produce the Low-Level Design (LLD) for Phase 3. Deliver:
- Exact C# DTO and interface snippets: `FlightStatusRequest`, `ProviderResult`, `FlightStatusResult`, `UnifiedFlightStatus` enum, `IFlightStatusProvider`, `INormalizer`.
- Canonical JSON examples: sample request, AeroTrack response, QuickFlight response, unified responses for (AeroTrack-chosen, QuickFlight-chosen, None→Unknown).
- A set of xUnit test templates that express the acceptance criteria (normalization mappings, provider-selection logic, and validation failures).
Do NOT introduce fields or behaviors beyond `spec.md`. If anything is ambiguous, return a short clarification question instead of guessing."

Append the exact prompt and mark it as used for Phase 3.

## Phase 4 - Develop (document-driven)
- Prompt: Create a production-ready solution from the provided specification and low-level design. Use a layered architecture that follows Clean Architecture and SOLID principles. Build a backend API and a lightweight UI for the feature, with clear separation between Domain, Application, Infrastructure, API, UI, and Tests.

Requirements:

Use the specification and LLD as the single source of truth.
Do not introduce behavior or fields beyond what is defined in the spec.
Implement a backend with dependency injection, interfaces, validation, structured logging, and resilient provider handling.
Implement two deterministic provider stubs and a normalization layer that maps provider-specific statuses into a unified status model.
Implement provider-selection logic so that when both providers are usable, the one with the later timestamp wins; otherwise use the single usable provider; if neither is usable, return Unknown.
Build a simple UI with search form, result card, loading state, error state, and color-coded status display.
Follow enterprise coding standards: clear naming, nullable safety, separation of concerns, async patterns, reusable abstractions, and maintainable folder structure.
Add unit and integration tests for normalization, provider selection, validation, and API behavior.
Produce a runnable solution with setup instructions and a documented project structure.
Keep the implementation professional, extensible, and reusable for future features beyond this current app.

## Phase 5 - Test (document-driven)
- Prompt: "Add and run unit tests and lightweight integration tests verifying normalization rules, provider-selection logic, validation behavior, and API response shapes as described in `spec.md`. Capture test run output in `tests/README.md`."

## Phase 6 - Deploy
- Prompt: "Document how to run the solution from a clean clone: prerequisites, build commands, how to start API and UI, and how to run tests. Update `README.md` with these steps."

## Phase 7 - Operate
- Prompt: "Review logging, failure handling, and observability. Ensure meaningful events are logged for provider failures, normalization decisions, and fallback behavior. Add operation notes to `reflection.md`."

## Master reusable prompt
- "Follow `spec.md` as the source of truth. For the given phase (Analysis|Architecture|Design|Develop|Test|Deploy|Operate), perform the phase tasks, produce the required artifacts (docs, tests, code), and leave a concise summary and next-step prompt in `prompts.md`. Use document-driven development: write failing tests that express acceptance criteria before implementing functionality."

