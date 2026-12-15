# DigitalHub Rooms

Meeting-room booking app with an Angular frontend and an ASP.NET Core API backed by SQLite.

- API, persistence, and integration tests → [backend/AGENTS.md](backend/AGENTS.md).
- UI, translations, and client tests → [frontend/AGENTS.md](frontend/AGENTS.md).
- Start with `rg` in the relevant feature directory and read the nearest tests. Use the [README](README.md#run-locally) for HTTPS setup and API examples, and the [assessment](DigitalHub_FullStack_Technical_Assessment.md) for original requirements.

## Shared contracts

- Keep the JSON envelope `{ data, error }`, HTTP status, and stable error keys aligned across the API and Angular client. Error messages include English and Arabic.
- Booking dates use `Africa/Cairo` with daylight saving time. Requests send ISO 8601 timestamps with `Z` or an explicit offset. The API returns UTC timestamps and is authoritative for booking rules and ownership.
