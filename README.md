# DigitalHub Rooms

An Angular and PrimeNG app for finding and booking DigitalHub meeting rooms. The .NET 10 API stores accounts, sessions, rooms, and bookings in SQLite.

## Run with Docker Compose

With Docker Engine and Docker Compose installed (or Docker Desktop in Linux-container mode), run the following from the repository root.

```sh
docker compose up --build --wait
docker compose cp web:/data/caddy/pki/authorities/local/root.crt ../digitalhub-root.crt
```

Trust `digitalhub-root.crt` in your system or browser certificate store once. On Windows, run the following in PowerShell. [Caddy certificate trust instructions](https://caddyserver.com/docs/running#local-https-with-docker)

```powershell
Import-Certificate -FilePath ..\digitalhub-root.crt -CertStoreLocation Cert:\CurrentUser\Root
```

Open [https://localhost:8443](https://localhost:8443/) and select **Demo Alice**, **Demo Bob**, or **Create an account**. Compose runs the production build, applies SQLite migrations, seeds the demo accounts, and serves the UI and API over the same HTTPS origin. Set `DIGITALHUB_HTTPS_PORT` if port `8443` is already in use. The [Swagger UI](https://localhost:8443/swagger) is available at the same origin.

`docker compose logs -f` follows both services. `docker compose down` stops the stack and keeps the database, session keys, and local HTTPS certificate. `docker compose down --volumes` deletes them.

## Run locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Node.js 22 (22.12 or later) or 24 LTS. The frontend uses Angular 21 and PrimeNG 21. [Angular version compatibility](https://angular.dev/reference/versions) · [PrimeNG 21](https://primeng.dev/migration/v21)

From `backend`, the .NET CLI automatically selects the latest installed stable .NET 10 SDK, starting at `10.0.100`. Run `dotnet --version` there to see which SDK the project uses, or `dotnet --list-sdks` to check which SDKs are installed. [SDK selection settings](backend/global.json)

Start the API in one terminal from the repository root.

```sh
cd backend
dotnet dev-certs https --trust
dotnet run --project WebApi
```

The Development API listens at `https://localhost:7080` and applies SQLite migrations on startup. Explore the [Swagger UI](https://localhost:7080/swagger) or view the [OpenAPI document](https://localhost:7080/openapi/v1.json).

Start the frontend in a second terminal from the repository root. Reusing the trusted development certificate gives both servers HTTPS for the session cookies.

```sh
cd frontend
npm ci
mkdir .ssl
dotnet dev-certs https --export-path .ssl/localhost.pem --format PEM --no-password
npm run start:https
```

Open [DigitalHub Rooms](https://localhost:4200). Select **Create an account** to register with a display name, username, and password. The app signs you in and opens the page you originally requested, or the room directory if you came directly to registration. You can also select **Demo Alice** or **Demo Bob** to sign in immediately. Choose a room, pick a date, and select **New booking**. The schedule shows **Cancel** for bookings created by the signed-in user.

In the room directory, select **Find available rooms**. Enter a Cairo date, start and end times, and the minimum number of seats. Select **Book** on a result to open the booking form with the selected date and times. After you confirm the booking, select **View schedule** in the confirmation to see the new booking on the booked date.

Use **English** or **العربية** in the header to switch languages. The browser remembers the selection. Arabic uses a right-to-left layout. Validation messages and API errors follow the selected language.

### Frontend structure and checks

See the [frontend development guide](frontend/General-Structure.md) for the route map, API conventions, and feature workflow.

- `frontend/src/app/core` holds the API envelope, error and session interceptors, authentication guard, and workspace layout.
- `frontend/src/app/shared` holds common loading, error, and confirmation components.
- `frontend/src/app/features` holds the lazy-loaded sign-in page, room directory at `/rooms`, availability search at `/rooms/availability`, and schedule and booking form at `/rooms/:id/schedule`. The schedule’s selected Cairo date can be shared through the `date` query parameter in `yyyy-MM-dd` format.
- `frontend/src/environments` holds the API base URL and demo account settings shared by all builds.

Run `npm test -- --watch=false` and `npm run build` from `frontend`. The tests cover Cairo daylight-saving conversion, booking time boundaries, and error localization. Run `dotnet test DigitalHub.slnx` from `backend` for the booking-rule unit tests and API integration tests.

GitHub Actions builds and tests both apps on pull requests targeting `dev`. Each successful job uploads its build under **Artifacts** in the workflow run, as `digitalhub-api` or `digitalhub-frontend`.

### Deploy to MonsterASP.NET

In **Git deploy**, connect the GitHub repository and choose **Build .NET app**. Pull the release branch, select `backend/WebApi/WebApi.csproj`, and click **Build & publish**. Publishing from the full repository uses Node.js and npm to build Angular into the API's `wwwroot`. Angular routes and `/api` then share the same origin. For an API-only publish, pass `-p:BuildAngularOnPublish=false`.

In **Scripting → Environment variables**, set `Database__MigrateOnStartup` to `true` so the API applies SQLite migrations before seeding the demo accounts. Keep the live SQLite file between deployments. Enable HTTPS for the domain so browsers can send the secure session cookie, then enable the HTTP-to-HTTPS redirect once HTTPS responds. [MonsterASP.NET Git deploy guide](https://help.monsterasp.net/websites/git-deploy/github-repository)

Check `/healthz`, open the app at the site root, and sign in with a demo account to verify that the published Angular build can reach the API.

## Assumptions

These are the places where the brief was open to interpretation, or where this solution deliberately goes beyond it.

- **Office time zone.** All rooms are in one office in Cairo, so the 08:00–20:00 window, the "same day" rule, and the `date` parameter use `Africa/Cairo` time, including daylight saving time. Clients send timestamps with `Z` or an explicit offset. Timestamps without an offset are rejected so that the server never guesses a time zone. The API stores and returns UTC.
- **Sign-in was added.** The brief has no accounts, but **Booked by** as free text would let anyone book or cancel in someone else's name. Employees therefore sign in, using a registered account or one of the seeded demo accounts. Every room and booking endpoint requires a session, and every write requires a CSRF token.
- **Booked by comes from the account.** The `Booking` record stores its creator's user ID instead of a free-text `BookedBy` column. Responses still include `bookedBy`, set to the creator's display name. The booking form shows it as a read-only field, and the API ignores any creator a client sends.
- **Only the creator can cancel.** The schedule shows **Cancel** only on your own bookings, and the API returns `403` for anyone else's. Cancelling deletes the booking.
- **Boundary rules.** A booking may start exactly at 08:00, end exactly at 20:00, and last exactly four hours. One booking may start at the moment another ends. "Not in the past" is checked against the start time, so a booking cannot start earlier than the current moment, even on the same day.
- **Status codes.** In addition to `400` for invalid input and `409` for an overlap, the API returns `404` for an unknown room or booking, `401` without a session, and `403` when cancelling another user's booking.
- **Where the overlap check lives.** `BookingService` validates the time rules. The overlap check and the insert run together in one SQLite write transaction in `BookingRepository`, so two simultaneous requests for the same slot cannot both succeed. The second one gets `409`.
- **HTTPS everywhere.** The session cookie is marked `Secure`, so the local setup and Docker Compose both use HTTPS. That is why the run steps include trusting a development certificate.

## What I would add with more time

- Unit tests for the overlap query against an in-memory SQLite database. Overlap and back-to-back cases are currently covered by the API integration tests in `BookingTests.cs`.
- An optional plain-HTTP development profile to make a first local run quicker.
- Recurring bookings, editing a booking, and letting an admin cancel any booking.
- Room management screens, and a week view of the schedule.
- Browser end-to-end tests for the booking and cancellation flows.
- A server database such as PostgreSQL with an exclusion constraint for overlaps, if the app needed more than one writer at scale.

## Further reference

### Authentication

Register with a username and a password of 8–128 characters. At startup in any environment, the API adds these shared demo accounts if they are missing. [API settings](backend/WebApi/appsettings.json)

| Username | Demo password |
| --- | --- |
| `demo.alice` | `Password123!` |
| `demo.bob` | `Password123!` |

On startup, demo accounts that still use the previous default password switch to the configured seed password. If you set a custom password for a demo account, continue using it.

Login returns the user profile and sets a secure, HttpOnly cookie linked to a SQLite session. The session expires seven days after login. `GET /api/auth/me` returns the current profile, and `POST /api/auth/logout` ends the session immediately.

Before registration, login, or any other API write, get `data.csrfToken` from `GET /api/auth/csrf` and send it as the `X-XSRF-TOKEN` header. Fetch a fresh CSRF token after login or logout. For cross-origin Angular calls, use `withCredentials: true` and a configured same-site HTTPS origin so the browser sends both cookies.

When upgrading from the original authentication schema, apply the migrations and sign in again. The cookie-session migration preserves user accounts.

### Rooms and bookings

The rooms migration seeds Atlas, Cedar, Nile, Lotus, and Horizon. All room and booking endpoints require a signed-in session. Send the session-bound CSRF token on `POST` and `DELETE`.

| Endpoint | Result |
| --- | --- |
| `GET /api/rooms` | List the five rooms with their ID, name, capacity, and floor. |
| `GET /api/rooms/availability?startTime=…&endTime=…&minimumCapacity=…` | List rooms with enough seats that are free for the entire slot. |
| `GET /api/rooms/{id}/bookings?date=yyyy-MM-dd` | List a room's bookings for the given Cairo date in start-time order. |
| `POST /api/bookings` | Create a booking and return it with `201 Created`. |
| `DELETE /api/bookings/{id}` | Cancel a booking you created and return `200 OK` with null data. |

To create a booking, submit a room ID, a title of up to 200 characters, and ISO 8601 timestamps with `Z` or a numeric UTC offset. Use a future date when trying this example.

```json
{
  "roomId": 1,
  "title": "Sprint planning",
  "startTime": "2027-06-01T09:00:00+03:00",
  "endTime": "2027-06-01T10:00:00+03:00"
}
```

The API uses Cairo time to enforce the same-day 08:00–20:00 booking window, including daylight saving time. Bookings can last up to four hours, and one booking may start when another ends. Booking responses use UTC for `startTime`, `endTime`, and `createdAt`. The API derives `bookedBy` from the creator's account and sets `canCancel` for that user.

Availability accepts the same timestamp format and booking time rules. `minimumCapacity` must be a positive integer. The endpoint returns `200 OK` with an empty list when no rooms match. The booking endpoint checks availability again when a booking is submitted.

Invalid requests return `400`, overlap conflicts return `409`, and missing rooms or bookings return `404`. Trying to cancel another user's booking returns `403`. The error object provides a message in English and Arabic.

### Frontend access

Development allows browser requests from `https://localhost` on ports `3000`, `4200`, and `5173`. Edit `Cors:AllowedOrigins` if your frontend uses a different HTTPS origin. Use the exact scheme, host, and port without a trailing slash. [Development settings](backend/WebApi/appsettings.Development.json)

For deployments outside Development, the allowlist is empty by default. Set `Cors__AllowedOrigins__0` to your frontend origin, for example `https://app.example.com`. Use `Cors__AllowedOrigins__1` for a second origin.

The Angular development server proxies `/api` to the local HTTPS API. In a split deployment, serve `frontend/dist/digitalhub-frontend/browser` over HTTPS, route `/api` to the backend, and serve `index.html` for Angular routes.

### SQLite configuration and migrations

The default connection string creates `backend/WebApi/digitalhub.db` when you apply the migrations. Set `ConnectionStrings__AppDb` to use another SQLite database. Ordinary relative database paths resolve from the API content root. [API settings](backend/WebApi/appsettings.json)

Apply migrations before starting the API when automatic migrations are disabled. Development and Docker Compose apply them on startup. Set `Database__MigrateOnStartup=true` to enable automatic migrations in other deployments.

After changing the data model, run the following from `backend`. Review the generated migration and snapshot before applying it.

```sh
dotnet tool restore
dotnet ef migrations add YourMigration --project Infrastructure --startup-project WebApi --output-dir Persistence/Migrations
dotnet ef database update --project Infrastructure --startup-project WebApi
```

## Response format

Every JSON API response includes both `data` and `error`. Successful responses set `error` to `null`. A successful delete returns `200 OK` with `{"data":null,"error":null}`.

A paged lookup returns its results and pagination metadata in `data`.

```json
{
  "data": {
    "list": [{ "id": 1, "name": "Example" }],
    "paginationInfo": { "currentPage": 1, "pageSize": 10, "totalPages": 1, "totalItems": 1 }
  },
  "error": null
}
```

Failures keep their HTTP status and return `data: null` with an `error` object. Use `error.messageKey` for client-side handling and `error.traceId` to correlate the response with server logs.

```json
{
  "data": null,
  "error": {
    "messageKey": "record_not_found",
    "messageEn": "The requested record was not found.",
    "messageAr": "لم يتم العثور على السجل المطلوب.",
    "traceId": "00-0123456789abcdef0123456789abcdef-0123456789abcdef-00"
  }
}
```

For validation failures, `error.details` maps each field name to an array of message pairs. A page size of 101 produces the following detail map for an endpoint that uses the shared paging model.

```json
{
  "PageSize": [
    {
      "messageEn": "Enter a value between 1 and 100.",
      "messageAr": "أدخل قيمة بين 1 و100."
    }
  ]
}
```

## Development guides

The [backend guide](backend/General-Structure.md) covers the project layout, adding a feature, and adding English and Arabic error translations. The [frontend guide](frontend/General-Structure.md) covers routes, API conventions, and the feature workflow.
