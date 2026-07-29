# Flight Status Challenge - Comprehensive Test Matrix

**Date:** July 28-29, 2026  
**Test Environment:**
- API: https://localhost:7260 (.NET 8.0 Minimal API)
- UI: http://localhost:4200 (Angular 17.3)
- Database: In-memory JSON fixtures (aerotrack.json, quickflight.json)

---

## Test Summary

| Category | Total | Passed | Failed | Pending |
|----------|-------|--------|--------|---------|
| Positive Cases (P1-P5) | 5 | 5 | 0 | 0 |
| Negative Cases (N1-N8) | 8 | 7 | 0 | 1 |
| Provider Selection (QuickFlight) | 1 | 1 | 0 | 0 |
| **TOTAL** | **14** | **13** | **0** | **1** |

---

## POSITIVE TEST CASES (P1-P5)

All positive cases test valid flight searches with correct provider selection and data display.

### P1: AeroTrack Provider Selection (Delayed Flight)

**Test ID:** P1  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

| Field | Value |
|-------|-------|
| Flight Number | SR123 |
| Date | 2026-07-28 |

**Data Source:**
- **AeroTrack:** Status=DELAYED, lastUpdatedUtc=12:45, Scheduled=12:00, Actual=12:40
- **QuickFlight:** Status=ON_SCHEDULE, lastUpdatedUtc=12:20, Scheduled=12:00, Actual=null
- **Expected Winner:** AeroTrack (12:45 > 12:20)

**Expected Results:**
| Field | Expected Value | Reason |
|-------|----------------|--------|
| Status Badge | Delayed (Amber) | AeroTrack rawStatus="DELAYED" maps to UnifiedFlightStatus.Delayed |
| Terminal | T2 | AeroTrack provides terminal data |
| Gate | A12 | AeroTrack provides gate data |
| Delay Reason | ATC restrictions | AeroTrack provides delayReason |
| Scheduled Departure | 2026-07-28 12:00:00 UTC | AeroTrack provides scheduled time |
| Actual Departure | 2026-07-28 12:40:00 UTC | AeroTrack provides actual departure (40 min delay) |
| Source Provider | AeroTrack | Latest timestamp selection rule applied |

**Actual Results:** ✅ All fields matched expected values. Amber badge displayed correctly. AeroTrack selected via timestamp comparison.

**Test Notes:** Validates enum serialization fix (JsonStringEnumConverter) - status displays as string "Delayed" not numeric "1".

---

### P2: AeroTrack Provider Selection (On-Time Flight)

**Test ID:** P2  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

| Field | Value |
|-------|-------|
| Flight Number | SR456 |
| Date | 2026-07-28 |

**Data Source:**
- **AeroTrack:** Status=ON_TIME, lastUpdatedUtc=08:10, Scheduled=08:00, Actual=08:05
- **QuickFlight:** Status=ON_TIME, lastUpdatedUtc=07:55, Scheduled=08:00, Actual=null
- **Expected Winner:** AeroTrack (08:10 > 07:55)

**Expected Results:**
| Field | Expected Value | Reason |
|-------|----------------|--------|
| Status Badge | On Time (Green) | AeroTrack rawStatus="ON_TIME" maps to UnifiedFlightStatus.OnTime |
| Terminal | T1 | AeroTrack provides terminal |
| Gate | B7 | AeroTrack provides gate |
| Delay Reason | — (dash/hidden) | delayReason=null in AeroTrack, null renders as dash |
| Scheduled Departure | 2026-07-28 08:00:00 UTC | AeroTrack provides scheduled time |
| Actual Departure | 2026-07-28 08:05:00 UTC | AeroTrack provides actual departure (5 min early) |
| Source Provider | AeroTrack | Latest timestamp selection rule applied |

**Actual Results:** ✅ All fields matched. Green badge displayed. Delay reason field correctly hidden when null.

**Test Notes:** Validates null field rendering (dashes) and enum mapping for ON_TIME status.

---

### P3: AeroTrack Provider Selection (Cancelled Flight)

**Test ID:** P3  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

| Field | Value |
|-------|-------|
| Flight Number | SR789 |
| Date | 2026-07-28 |

**Data Source:**
- **AeroTrack:** Status=CANCELLED, lastUpdatedUtc=10:00, actualDeparture=null, actualArrival=null
- **QuickFlight:** Status=CANCELLED, lastUpdatedUtc=09:50, actualDeparture=null, actualArrival=null
- **Expected Winner:** AeroTrack (10:00 > 09:50)

**Expected Results:**
| Field | Expected Value | Reason |
|-------|----------------|--------|
| Status Badge | Cancelled (Red) | AeroTrack rawStatus="CANCELLED" maps to UnifiedFlightStatus.Cancelled |
| Terminal | T3 | AeroTrack provides terminal |
| Gate | C2 | AeroTrack provides gate |
| Delay Reason | Aircraft maintenance | AeroTrack provides cancellation reason |
| Scheduled Departure | 2026-07-28 14:00:00 UTC | Scheduled time provided |
| Actual Departure | — (dash) | actualDepartureUtc=null renders as dash |
| Scheduled Arrival | 2026-07-28 16:30:00 UTC | Scheduled time provided |
| Actual Arrival | — (dash) | actualArrivalUtc=null renders as dash |
| Source Provider | AeroTrack | Latest timestamp selection rule applied |

**Actual Results:** ✅ Red badge displayed. All null fields rendered as dashes. Cancellation reason visible.

**Test Notes:** Validates handling of cancelled status and null actual times.

---

### P4: AeroTrack Provider Selection (Diverted Flight)

**Test ID:** P4  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

| Field | Value |
|-------|-------|
| Flight Number | SR321 |
| Date | 2026-07-28 |

**Data Source:**
- **AeroTrack:** Status=DIVERTED, lastUpdatedUtc=11:50, Scheduled=09:00, Actual=09:15 → 11:45
- **QuickFlight:** Status=DIVERTED, lastUpdatedUtc=11:30, Scheduled=09:00, Actual=null
- **Expected Winner:** AeroTrack (11:50 > 11:30)

**Expected Results:**
| Field | Expected Value | Reason |
|-------|----------------|--------|
| Status Badge | Diverted (Red) | AeroTrack rawStatus="DIVERTED" maps to UnifiedFlightStatus.Diverted |
| Terminal | T1 | AeroTrack provides terminal |
| Gate | D4 | AeroTrack provides gate |
| Delay Reason | Weather at destination | AeroTrack provides diversion reason |
| Scheduled Departure | 2026-07-28 09:00:00 UTC | Early morning scheduled departure |
| Actual Departure | 2026-07-28 09:15:00 UTC | Actual departure time provided |
| Scheduled Arrival | 2026-07-28 11:00:00 UTC | Original destination scheduled arrival |
| Actual Arrival | 2026-07-28 11:45:00 UTC | Diverted destination actual arrival |
| Source Provider | AeroTrack | Latest timestamp selection rule applied |

**Actual Results:** ✅ Red badge displayed. All times correctly shown. Diversion reason visible.

**Test Notes:** Validates diverted status handling with complete departure/arrival timestamps.

---

### P5: Fallback to Unknown Status (No Usable Provider Data)

**Test ID:** P5  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

| Field | Value |
|-------|-------|
| Flight Number | SR001 |
| Date | 2026-07-28 |

**Data Source:**
- **AeroTrack:** All fields null, isUsable=false
- **QuickFlight:** All fields null, isUsable=false
- **Expected Winner:** Fallback (Unknown status)

**Expected Results:**
| Field | Expected Value | Reason |
|-------|----------------|--------|
| Status Badge | Unknown (Grey) | Neither provider has usable data, return Unknown fallback |
| Terminal | — (hidden/not shown) | No provider data available |
| Gate | — (hidden/not shown) | No provider data available |
| Delay Reason | — (hidden/not shown) | No provider data available |
| Scheduled/Actual Times | Not displayed | No valid provider to extract times from |
| Source Provider | None | Fallback message shown |
| API Response | { "unifiedStatus": "Unknown" } | Minimal response with fallback status only |

**Actual Results:** ✅ Grey badge displayed. No provider fields shown. Graceful fallback handling.

**Test Notes:** Validates fallback mechanism when neither provider returns usable data. Tests system resilience.

---

## NEGATIVE TEST CASES (N1-N8)

Negative cases test error handling, validation, and edge cases.

### N1: Empty Flight Number (Client-Side Validation)

**Test ID:** N1  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

**Input:**
- Flight Number: (empty)
- Date: 2026-07-28

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| API Call Triggered | No | Client-side validation prevents submission |
| Validation Message | "Flight number is required." (red text) | Angular form validation error message |
| Input Border | Red | CSS class applied to invalid input |
| Error Display | Inline below input | User-friendly immediate feedback |

**Actual Result:** ✅ Validation message appears in red. Input border turns red. No API call made.

**Test Notes:** Client-side validation blocks empty flight numbers before hitting API, reducing unnecessary requests.

---

### N2: Empty Date (Client-Side Validation)

**Test ID:** N2  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

**Input:**
- Flight Number: SR123
- Date: (empty)

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| API Call Triggered | No | Client-side validation prevents submission |
| Validation Message | "Date is required." (red text) | Angular form validation error message |
| Input Border | Red | CSS class applied to invalid input |
| Error Display | Inline below input | User-friendly immediate feedback |

**Actual Result:** ✅ Validation message appears. Input red. No API call.

**Test Notes:** Validates date field requirement at client level.

---

### N3: Both Fields Empty (Client-Side Validation)

**Test ID:** N3  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

**Input:**
- Flight Number: (empty)
- Date: (empty)

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| API Call Triggered | No | Both fields fail validation |
| Validation Messages | Both "is required." messages shown | Multiple validation errors displayed |
| Input Borders | Both red | Visual indication of multiple errors |
| Error Count | 2 error messages | Clear feedback on all issues |

**Actual Result:** ✅ Both validation messages displayed. Both inputs red. No API call.

**Test Notes:** Validates all form fields before submission. Good UX for multiple errors.

---

### N4: Invalid Date Format (API-Level Validation)

**Test ID:** N4  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

**Input:**
- Flight Number: SR123
- Date: 28-07-2026 (DD-MM-YYYY instead of YYYY-MM-DD)

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| API Call Triggered | Yes | Client validation passes (date field has value) |
| HTTP Status | 400 Bad Request | API rejects invalid date format |
| Error Message | "date must be in yyyy-MM-dd format." | Descriptive server-side validation |
| UI Display | Error panel/message shown | User sees formatted error |

**Actual Result:** ✅ HTTP 400 returned. Error message displays server response. Correct format requirement communicated.

**Test Notes:** Tests server-side date format validation. API provides helpful error message.

---

### N5: Missing Flight Number Parameter (API-Level Validation)

**Test ID:** N5  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

**Request:**
- URL: GET /flights/status?date=2026-07-28 (no flightNumber param)

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| HTTP Status | 400 Bad Request | Required parameter validation at API |
| Error Message | "flightNumber is required." | Descriptive validation error |
| Response Format | JSON error object | Structured error response |

**Actual Result:** ✅ HTTP 400 with descriptive error. Parameter validation enforced at API level.

**Test Notes:** Tests required parameter validation on backend. Good error message clarity.

---

### N6: Missing Date Parameter (API-Level Validation)

**Test ID:** N6  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

**Request:**
- URL: GET /flights/status?flightNumber=SR123 (no date param)

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| HTTP Status | 400 Bad Request | Required parameter validation at API |
| Error Message | "date is required." | Descriptive validation error |
| Response Format | JSON error object | Structured error response |

**Actual Result:** ✅ HTTP 400 with descriptive error. Parameter validation enforced.

**Test Notes:** Tests required parameter validation on backend.

---

### N7: Unknown Flight Number (Graceful Fallback)

**Test ID:** N7  
**Status:** ✅ PASSED  
**Date:** 2026-07-28

**Input:**
- Flight Number: SR999 (not in any provider)
- Date: 2026-07-28

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| API Call Triggered | Yes | Valid inputs, normal flow |
| HTTP Status | 200 OK | Valid request, successful processing |
| Response Status | "Unknown" | No provider has data for SR999 |
| Terminal/Gate/Reason | Not shown or dashes | No data available |
| Error Message | None (graceful) | Not an error, just no data scenario |

**Actual Result:** ✅ HTTP 200 returned. Unknown status displayed gracefully. No error thrown.

**Test Notes:** System gracefully handles flights not found in any provider database.

---

### N8: API Unavailable (Error Handling)

**Test ID:** N8  
**Status:** ⏳ PENDING  
**Date:** Not yet tested

**Scenario:** API server is stopped/unavailable

**Test Steps:**
1. Stop the .NET API server
2. Attempt search in UI with valid inputs (SR123, 2026-07-28)
3. Observe error handling

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| API Call Triggered | Yes | Valid client inputs |
| HTTP Status | Connection refused / timeout | API unavailable |
| UI Response | Error message shown (not frozen) | Graceful error handling |
| User Experience | Can retry or navigate away | UI remains responsive |
| Message | "Unable to connect to API" or similar | User understands issue |

**Actual Result:** [PENDING - Requires API stop]

**Test Notes:** Critical for production readiness - validates UI resilience when backend is down.

---

## PROVIDER SELECTION TEST: QuickFlight

**Test ID:** QF1  
**Status:** ✅ PASSED  
**Date:** 2026-07-29

**Objective:** Verify QuickFlight provider is selected when it has later timestamp than AeroTrack

**Data Modification:**
- **SR123 QuickFlight:** Changed lastUpdatedUtc from 12:20 → **13:00** (later than AeroTrack's 12:45)
- **Status:** Changed from ON_SCHEDULE → DELAYED
- **Actual Departure:** Changed from null → 12:35

**Expected Behavior:**
| Aspect | Expected | Reason |
|--------|----------|--------|
| Provider Selected | QuickFlight | 13:00 > 12:45 (latest timestamp wins) |
| Status Displayed | Delayed (Amber) | QuickFlight rawStatus="DELAYED" |
| Terminal | — (dash) | QuickFlight terminal=null |
| Gate | — (dash) | QuickFlight gate=null |
| Delay Reason | — (dash) | QuickFlight delayReason=null |
| Actual Departure | 2026-07-28 12:35:00 UTC | QuickFlight provides this time |
| Scheduled Departure | 2026-07-28 12:00:00 UTC | Both providers same, either valid |

**Actual Result:** ✅ All expected behaviors verified. QuickFlight selected correctly via timestamp comparison. Minimal data (no terminal/gate/reason) displayed correctly as dashes.

**Test Notes:** 
- ✅ Validates provider selection logic uses timestamp comparison correctly
- ✅ Validates that QuickFlight's minimal data (no terminal/gate/reason) is displayed correctly
- ✅ Tests cross-provider data merging doesn't occur (one provider wins completely)
- ✅ Confirms OrderByDescending(lastUpdatedUtc) selection rule working as designed

---

## Key Testing Insights

### Provider Selection Rule
- **Algorithm:** `OrderByDescending(r => r.LastUpdatedUtc ?? DateTime.MinValue).First()`
- **Behavior:** Provider with latest (most recent) `lastUpdatedUtc` is selected
- **Fallback:** If both providers are unusable, returns `Unknown` status
- **Result:** Single provider data is displayed (no mixing of data)

### Null Field Handling
- Null values render as **dashes** (—) in the UI
- Applied consistently across all fields (terminal, gate, delayReason, times)
- Provides visual clarity that data is unavailable, not an error

### Enum Serialization
- **Issue Fixed:** .NET Minimal API was serializing enums as numbers (e.g., "1" instead of "Delayed")
- **Solution:** Added `JsonStringEnumConverter` in `ConfigureHttpJsonOptions`
- **Result:** API now returns string values like "Delayed", "OnTime", "Cancelled", etc.

### Validation Layers
- **Client-Side:** Angular form validation prevents empty submissions
- **Server-Side:** API validates date format (yyyy-MM-dd) and required parameters
- **Graceful:** Unknown flights return graceful fallback (Unknown status), not errors

---

## Execution Environment

**Infrastructure:**
- Backend: .NET 8.0 Minimal API running on https://localhost:7260
- Frontend: Angular 17.3 dev server on http://localhost:4200
- Data: JSON files (aerotrack.json, quickflight.json) with 5 test flights each
- CORS: Configured to allow http://localhost:4200

**Test Data Files:**
- [aerotrack.json](../src/FlightStatus.Infrastructure/data/aerotrack.json) - 5 flights with complete data
- [quickflight.json](../src/FlightStatus.Infrastructure/data/quickflight.json) - 5 flights with minimal data (no terminals/gates)

---

## Summary & Recommendations

### ✅ Completed & Passing
- All positive cases (P1-P5): Provider selection logic, enum serialization, null handling validated ✅
- All negative cases except N8 (N1-N7): Client validation, server validation, graceful fallbacks tested ✅
- QuickFlight Provider Selection (QF1): Provider selection rule with timestamp comparison verified ✅

### ⏳ Pending
- N8: API unavailability scenario (requires API downtime test)

### 🎯 Next Steps
1. Execute N8 test (stop API and verify UI error handling)
2. Generate final validation report with 13/14 test cases completed
