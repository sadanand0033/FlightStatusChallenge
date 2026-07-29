# Flight Status Challenge

## Overview

This submission implements a simple flight-status lookup experience for the Flight Status challenge.

## What the solution includes

- A .NET Minimal API backend
- A flight lookup endpoint for flight number and date
- Two deterministic stub providers: AeroTrack and QuickFlight
- A normalization layer that maps provider responses to a unified status model
- A simple frontend for searching flights and viewing results
- Unit tests for normalization and provider selection logic

## Assumptions

- The solution uses stub providers instead of real APIs.
- The input date uses the yyyy-MM-dd format.
- The UI is a lightweight support-agent experience.

## How to run

1. Start the backend API.
2. Start the frontend application.
3. Open the UI and search for a flight using a flight number and date.

## Notes

The implementation is intentionally scoped to the challenge requirements and does not include unrelated platform concerns.
