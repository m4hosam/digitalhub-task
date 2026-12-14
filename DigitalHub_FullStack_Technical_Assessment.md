# Full Stack Developer Assessment

**.NET Core and Angular** · DigitalHub Engineering Team, Technical Assessment

## The task

Our office has several meeting rooms, and people currently book them through a shared spreadsheet. Double bookings happen often. Build a small web application that lets employees see the rooms, check their bookings for a given day and book a room without clashing with an existing booking.

We are interested in how you structure the solution and how you handle the booking rules, not in visual polish. If you can't finish everything, mention what's missing in your README.

## Backend (ASP.NET Core Web API, .NET 8 or later)

### Data

| Entity | Fields |
| --- | --- |
| Room | Id, Name, Capacity, Floor |
| Booking | Id, RoomId, Title, BookedBy (name or email), StartTime, EndTime, CreatedAt |

Seed the database with 4 or 5 rooms. There's no need for a room management screen. Use EF Core with SQLite or the InMemory provider so the project runs without any setup.

### Endpoints

| Endpoint | Purpose |
| --- | --- |
| `GET /api/rooms` | List all rooms |
| `GET /api/rooms/{id}/bookings?date=` | Bookings for a room on a given day, ordered by start time |
| `POST /api/bookings` | Create a booking |
| `DELETE /api/bookings/{id}` | Cancel a booking |

### Booking rules

1. A booking can't overlap with an existing booking in the same room. Back-to-back bookings (one ends at 10:00 and the next starts at 10:00) are allowed.
2. The end time must be after the start time, and a booking can't be made in the past.
3. Bookings must fall within working hours, 08:00 to 20:00, on the same day.
4. A booking can't be longer than 4 hours.

A request that breaks a rule should return a clear error message the frontend can show. Use 400 for invalid input and 409 for a conflict with an existing booking.

### General expectations

- Keep the controllers thin, put the booking logic in a service, and use dependency injection.
- Use request and response DTOs instead of exposing entities.
- Enable Swagger and allow CORS for the Angular app.

## Frontend (Angular 16 or later)

- **Rooms page:** shows the rooms with their name, capacity and floor.
- **Room schedule:** after selecting a room and a date, the user sees that day's bookings for the room.
- **Booking form:** title, booked by, start time and end time. Validate the form on the client side and also show any errors returned by the API, for example when the slot was just taken.
- **Cancel:** the user can cancel a booking from the schedule after a confirmation.
- All HTTP calls should go through Angular services. Show something sensible while data is loading or when a request fails.

Use any UI library you like, or none.

## Optional extras

Only if you have finished the main part:

- An endpoint and screen to find free rooms for a given time slot and minimum capacity
- Unit tests for the booking rules, especially the overlap check
- A docker-compose file that runs the API and the frontend together

## What to send back

- A link to a public Git repository (GitHub, GitLab or Azure DevOps) containing both projects. Please commit as you go rather than in a single commit.
- A README that explains how to run the project, any assumptions you made, and what you would change or add with more time.

## How we review it

We'll clone the repository and run it locally, so please make sure the steps in the README work on a clean machine. When reviewing, we look at:

- Whether the booking rules are implemented correctly, including edge cases
- How the code is organised on both the backend and the frontend
- API design, validation and error handling
- Readability and naming
- The README and commit history

If you are invited to the next stage, we'll go through your solution together and discuss your decisions.

> If anything is unclear, make a reasonable assumption and note it in the README, or reply to the email that came with this task.

---

DigitalHub · New Cairo, Egypt · digitalhub.com.eg
