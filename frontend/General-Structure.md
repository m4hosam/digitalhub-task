# Frontend development guide

DigitalHub Rooms is an Angular 21 app using standalone components and PrimeNG 21. [main.ts](src/main.ts) bootstraps the root router outlet. [app.config.ts](src/app/app.config.ts) configures routing, the HTTP interceptors, the localized title strategy, and the PrimeNG theme.

## Project structure

| Location | Responsibility |
| --- | --- |
| [`src/app/core/`](src/app/core) | App-wide API helpers, session state and guards, HTTP interceptors, localization, and the signed-in workspace layout |
| [`src/app/features/auth/`](src/app/features/auth) | Sign-in and registration pages and their shared layout |
| [`src/app/features/rooms/`](src/app/features/rooms) | Room directory, reusable room grid, availability search, and `RoomsService` |
| [`src/app/features/bookings/`](src/app/features/bookings) | Room schedule, reusable booking form, booking models, `BookingsService`, and Cairo time helpers |
| [`src/app/shared/`](src/app/shared) | Reusable loading, error, confirmation, branding, and language controls |
| [`src/environments/`](src/environments) | API base URL and development demo-account settings |
| [`src/styles.css`](src/styles.css) and [`public/`](public) | Global styling, design tokens, and static assets |

## Routes and booking flow

[app.routes.ts](src/app/app.routes.ts) lazy-loads sign-in at `/login` and registration at `/register`. The session guard protects the workspace routes and preserves the requested room page when it redirects to sign-in. [Authentication guards](src/app/core/auth/auth.guard.ts)

| Route | What it does |
| --- | --- |
| `/rooms` | Lists rooms and links to their schedules and the availability search |
| `/rooms/availability` | Finds rooms for a time slot and minimum capacity. The selected slot pre-fills the booking form |
| `/rooms/:id/schedule` | Shows bookings for the selected Cairo date, opens the booking form, and confirms cancellation for bookings marked `canCancel` |

The schedule reads its day from `?date=yyyy-MM-dd` and defaults to today in Cairo. Availability and booking forms share [office-time.ts](src/app/features/bookings/office-time.ts) for date keys, daylight-saving-aware conversion, and client validation. They send slot times as ISO UTC instants. The API assigns ownership and makes the final overlap check, so handle booking conflicts even when a slot was shown as available.

## API and localization

- Put HTTP calls in feature services and build URLs with `apiUrl()`. Use `ApiResponse<T>` for the `{ data, error }` envelope and `unwrap()` to return the payload to the caller. Use `loadState()` for loading, success, and error states on reads. [API helpers](src/app/core/api)
- `AuthService` exposes the current user and handles the session lookup. The session interceptor includes credentials and fetches a CSRF token for writes. The error interceptor converts HTTP failures to `ApiError`. [Auth service](src/app/core/auth/auth.service.ts) · [HTTP interceptors](src/app/core/interceptors)
- Add user-facing strings to both catalogs and use `I18n.t()` or `I18n.count()` for rendering. `I18n` updates the document language and direction, page titles, and PrimeNG calendar translations. Use CSS logical properties for directional spacing and alignment. [English and Arabic catalogs](src/app/core/i18n)
- Display API errors with the shared error component so summaries and field details update when the language changes. [Error component](src/app/shared/error-message/error-message.ts)

## Add a feature

1. Keep the standalone component, template, and styles with the feature. Use the existing reactive forms and signal patterns for form and view state.
2. Keep DTOs and HTTP methods in the feature model and service. Reuse the API helpers and shared UI components.
3. If the feature needs a page, add a lazy route with a localized title. Use the guarded workspace for signed-in pages.
4. Put specs beside the code they exercise. Existing specs cover Cairo time boundaries and DST, availability and booking, registration, and localized errors.

## Run and verify

Follow the [local HTTPS setup](../README.md#run-locally). The Angular dev server forwards `/api` to the local API at `https://localhost:7080`. `angular.json` swaps in the development environment with demo accounts when serving locally. [Angular configuration](angular.json) · [Development proxy](proxy.conf.json)

Run these commands from `frontend`.

```sh
npm ci
npm test -- --watch=false
npm run build
```

The production browser output is `dist/digitalhub-frontend/browser`. Serve it over HTTPS, forward `/api` to the backend, and send `index.html` for Angular routes.
