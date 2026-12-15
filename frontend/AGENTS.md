# Frontend

- From `frontend`, install dependencies with `npm ci`. Run `npm test -- --watch=false` and `npm run build`. Specs live alongside their source files.
- Start at `src/app/app.routes.ts` for lazy routes and `src/app/app.config.ts` for providers and the PrimeNG theme. Follow the existing standalone components and keep feature HTTP calls in Angular services.
- Reuse `src/app/core/api/` and the session and error interceptors in `src/app/core/interceptors/` for API calls. The session interceptor adds credentials and obtains a CSRF token for writes.
- Add user-facing text to both catalogs under `src/app/core/i18n/`. Preserve Arabic RTL behavior by using CSS logical properties for directional spacing and alignment.
- Use `src/app/features/bookings/office-time.ts` for date keys, conversion, and client validation. Keep the schedule's `date` query parameter in Cairo `yyyy-MM-dd` format.
- See the [frontend development guide](General-Structure.md) for the route map and feature workflow.
