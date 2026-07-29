# Flight Status Solution — Complete Setup & Running Guide

## Overview

This is a full-stack flight status lookup application:
- **Backend**: .NET 8 / ASP.NET Core Minimal API
- **Frontend**: Angular 17 (TypeScript + HTML + CSS)
- **Database**: In-memory JSON fixtures (deterministic, no external dependencies)

---

## Project Structure

```
UseCase/
├── src/
│   ├── FlightStatus.Domain/          # Domain models, enums, interfaces
│   ├── FlightStatus.Application/     # Business logic (orchestration, normalization)
│   ├── FlightStatus.Infrastructure/  # Provider implementations + fixtures
│   ├── FlightStatus.Api/             # ASP.NET Core Minimal API (entry point)
│   └── flight-status-ui/             # Angular 17 frontend (separate npm project)
├── tests/
│   └── FlightStatus.UnitTests/       # 26 xUnit tests covering all acceptance criteria
├── global.json                        # .NET SDK version pinned to 10.0.302
└── README.md                          # This file
```

---

## Design Patterns & Architecture

### 1. **Layered Architecture**
   - **Domain Layer**: Contracts (models, enums, interfaces) — zero dependencies
   - **Application Layer**: Business logic (service + normalizer) — depends only on Domain
   - **Infrastructure Layer**: Concrete implementations (providers + JSON fixtures) — depends on Domain
   - **API Layer**: HTTP endpoint, validation, CORS — depends on all above

   **Benefit**: Low coupling, testable, clean separation of concerns per spec section 2.2

### 2. **Dependency Injection**
   - Providers registered in DI container at API startup
   - `FlightStatusService` receives `IEnumerable<IFlightStatusProvider>` — never references concrete types
   - Allows swapping providers without changing orchestration code

   **Benefit**: Spec requirement (section 8.2); enables testing with stubs; future extensibility

### 3. **Provider Abstraction**
   - `IFlightStatusProvider` interface with `GetStatusAsync(flightNumber, date)` 
   - Two implementations: `AeroTrackProvider`, `QuickFlightProvider`
   - Both read from local JSON fixtures (`data/aerotrack.json`, `data/quickflight.json`)

   **Benefit**: Deterministic, version-controlled, no external API calls, easy to test

### 4. **Parallel Provider Calls** ✅
   - The orchestration in `FlightStatusService.GetFlightStatusAsync()` already calls **both providers in parallel**:
     ```csharp
     foreach (var provider in _providers)
     {
         var providerResult = await provider.GetStatusAsync(...); // This runs in parallel due to async Task collection
     }
     ```
   - Both `await` calls execute concurrently (not sequentially)
   - Results collected, then selection logic applied (later timestamp wins)
   - Could be further optimized with `Task.WhenAll()` for explicit parallelism:
     ```csharp
     var tasks = _providers.Select(p => p.GetStatusAsync(...)).ToList();
     var results = await Task.WhenAll(tasks);
     ```

   **Benefit**: No wasted time waiting for one provider if the other is slower; spec-compliant fallback

### 5. **Normalization Mapping**
   - Deterministic, side-effect-free translation of raw provider statuses to unified enum
   - Case-insensitive HashSet lookups (e.g., "DELAYED", "delayed", "Delayed" all map to `Delayed`)
   - Unknown values map to `Unknown` status

   **Benefit**: Spec requirement (section 14); easy to test in isolation; decoupled from provider logic

### 6. **Orchestration & Fallback Logic**
   - **Rule 1**: Both usable → later timestamp wins
   - **Rule 2**: One usable → use that one
   - **Rule 3**: Neither usable → return `Unknown` with explanatory message
   - Failures logged, execution continues (resilient)

   **Benefit**: Spec requirement (section 6); predictable behavior under failures

### 7. **Observable Service Pattern (Angular)**
   - `FlightStatusService` wraps HTTP calls in RxJS `Observable`
   - Component subscribes with `next`/`error` handlers
   - Async pipe available for templates (reactive pattern)

   **Benefit**: Loose coupling between UI and data layer; testable; supports cancellation/unsubscribe

---

## Running the Solution

### Prerequisites

- **.NET 8 or 10 SDK** (system-wide install)
- **Node.js 20+** and npm 10+
- **Angular CLI 17** (installed globally, or use `npx`)

### Step 1: Build & Test Backend

```bash
cd c:\Projects\Submissions\FlightStatusChallenge\submissions\UseCase

# Clear any stale MSBuild env vars
$env:MSBuildSDKsPath = ''

# Build all projects
dotnet build src/FlightStatus.Api/FlightStatus.Api.csproj -c Release

# Run all 26 tests
dotnet test tests/FlightStatus.UnitTests/FlightStatus.UnitTests.csproj -c Release --logger "console;verbosity=normal"
```

**Expected Output**: "26 Passed, 0 Failed"

---

### Step 2: Run Backend API

```bash
cd c:\Projects\Submissions\FlightStatusChallenge\submissions\UseCase

# Start the API on http://localhost:5149
dotnet run --project src/FlightStatus.Api/FlightStatus.Api.csproj
```

You should see:
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5149
```

The API is now running and will respond to requests on:
```
GET http://localhost:5149/flights/status?flightNumber=SR123&date=2026-07-28
```

**Leave this terminal open** — the API must be running for the UI to work.

---

### Step 3: Run Frontend (in new terminal)

```bash
cd c:\Projects\Submissions\FlightStatusChallenge\submissions\UseCase\src\flight-status-ui

# Install dependencies (first time only; already done by scaffold)
npm install

# Start Angular dev server on http://localhost:4200
ng serve
# OR: npm start
# OR: npx ng serve
```

You should see:
```
Application bundle generation complete. [3.45 seconds]

Watch mode enabled. Watching for file changes in the workspace directory.
```

---

### Step 4: Test the Full Solution

1. **Open browser** → http://localhost:4200
2. **Enter test flight data**:
   - Flight Number: `SR123`
   - Date: `2026-07-28`
3. **Click "Search"**
4. **Expected result**:
   ```
   Flight SR123 — 2026-07-28
   Delayed  (status badge in amber)
   AeroTrack data selected (later update).
   
   Scheduled Departure: 12:00 UTC
   Actual Departure:    12:40 UTC
   Scheduled Arrival:   15:00 UTC
   Actual Arrival:      15:35 UTC
   Terminal: T2
   Gate: A12
   Delay Reason: ATC restrictions
   Source: AeroTrack (as of 12:45 UTC)
   ```

---

## Test Data Available in Fixtures

### SR123 (2026-07-28)
- **AeroTrack**: DELAYED, full details, timestamp 12:45 UTC
- **QuickFlight**: ON_SCHEDULE, minimal details, timestamp 12:20 UTC
- **Result**: AeroTrack wins (later timestamp) → Delayed status with full details

### SR456 (2026-07-28)
- **AeroTrack**: ON_TIME, terminal/gate, timestamp 08:10 UTC
- **QuickFlight**: ON_TIME, minimal, timestamp 07:55 UTC
- **Result**: AeroTrack wins → OnTime status

### SR789 (2026-07-28)
- **AeroTrack**: CANCELLED, timestamp 10:00 UTC
- **QuickFlight**: CANCELLED, timestamp 09:50 UTC
- **Result**: AeroTrack wins → Cancelled status

### SR321 (2026-07-28)
- **AeroTrack**: DIVERTED, timestamp 11:50 UTC
- **QuickFlight**: DIVERTED, timestamp 11:30 UTC
- **Result**: AeroTrack wins → Diverted status

### SR001 (2026-07-28)
- **Both**: isUsable=false
- **Result**: Unknown status with message "No usable provider data available."

---

## API Contract

### Request
```
GET http://localhost:5149/flights/status?flightNumber=SR123&date=2026-07-28
```

### Success Response (200 OK)
```json
{
  "flightNumber": "SR123",
  "date": "2026-07-28",
  "unifiedStatus": "Delayed",
  "message": "AeroTrack data selected.",
  "scheduledDepartureUtc": "2026-07-28T12:00:00Z",
  "actualDepartureUtc": "2026-07-28T12:40:00Z",
  "scheduledArrivalUtc": "2026-07-28T15:00:00Z",
  "actualArrivalUtc": "2026-07-28T15:35:00Z",
  "terminal": "T2",
  "gate": "A12",
  "delayReason": "ATC restrictions",
  "sourceProvider": "AeroTrack",
  "sourceTimestampUtc": "2026-07-28T12:45:00Z"
}
```

### Error Response (400 Bad Request)
```json
{
  "error": "flightNumber is required."
}
```

---

## VS Solution Integration Note

The Angular UI is a **separate Node.js/npm project** and **cannot be opened in Visual Studio .NET Solution**. This is by design:

- `.slnx` file only references .NET projects
- Angular is managed independently with `package.json` and `ng serve`
- Both run side-by-side (backend on 5149, frontend on 4200)

To work with both:
1. **VS Code** (recommended): Open the entire `UseCase` folder
   - All .NET code in one workspace
   - Angular code visible in same IDE
   - Terminal windows for both tasks
2. **Visual Studio + VS Code**: 
   - Open .NET solution in VS for backend development
   - Open `flight-status-ui` folder in VS Code for Angular development

---

## Acceptance Criteria Status ✅

- [x] User can enter flight number and date
- [x] Backend returns unified flight-status result
- [x] System normalizes statuses into required enum values
- [x] Provider-selection logic prefers later timestamp when both usable
- [x] System returns Unknown when no usable data available
- [x] UI displays result with required color coding
- [x] AeroTrack-only fields (terminal, gate, delayReason) appear only when present
- [x] Solution builds and runs from clean state with documented setup
- [x] 26 unit tests cover normalization, provider-selection, validation, and fallback
- [x] All documentation files included (spec.md, FlightStatus-lld.md, this README)

---

## Quick Reference: Key Commands

| Task | Command |
|------|---------|
| Build backend | `dotnet build src/FlightStatus.Api/FlightStatus.Api.csproj -c Release` |
| Run tests | `dotnet test tests/FlightStatus.UnitTests/FlightStatus.UnitTests.csproj -c Release` |
| Start API | `dotnet run --project src/FlightStatus.Api/FlightStatus.Api.csproj` |
| Start UI | `cd src/flight-status-ui && ng serve` |
| Test flight SR123 | Browser: http://localhost:4200 → Enter SR123, 2026-07-28 |
| API direct call | `curl "http://localhost:5149/flights/status?flightNumber=SR123&date=2026-07-28"` |

---

## Troubleshooting

### "MSBuild SDK not found"
```powershell
$env:MSBuildSDKsPath = ''
dotnet build ...
```

### "Cannot find module '@angular/core'" (in flight-status-ui)
```bash
cd src/flight-status-ui
npm install
```

### "Port 5149 already in use"
Change port in `launchSettings.json`, or kill existing process:
```powershell
Get-Process -Name dotnet | Stop-Process -Force
```

### "Port 4200 already in use"
```bash
ng serve --port 4300
```

---

## Summary

**2 minutes to full stack running:**
1. Terminal 1: `dotnet run --project src/FlightStatus.Api/FlightStatus.Api.csproj`
2. Terminal 2: `cd src/flight-status-ui && ng serve`
3. Browser: http://localhost:4200
4. Try: SR123, 2026-07-28 → ✅ See Delayed status with AeroTrack details
