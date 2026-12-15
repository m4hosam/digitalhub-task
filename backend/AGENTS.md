# Backend

- Run `dotnet test DigitalHub.slnx` from `backend`. `global.json` selects the .NET SDK. For booking or authentication changes, start with `WebApi.Tests/BookingTests.cs` or `WebApi.Tests/AuthenticationTests.cs`.
- `WebApi` owns HTTP and authentication, `Services` owns business rules, `Core` owns entities and contracts, and `Infrastructure` owns EF Core and SQLite. Register feature services in `Services/DependencyInjection/ServiceExtensions.cs`.
- Booking validation lives in `Services/Bookings/BookingService.cs`. Preserve the atomic overlap check and insert in `Infrastructure/Repository/BookingRepository.cs`, including support for back-to-back bookings.
- Keep secure cookie sessions and session-bound CSRF for writes in `WebApi/Authentication/`. Add English and Arabic error translations in `Core/Errors/` and reuse the shared response handling.
- For EF model changes, use the [migration workflow](../README.md#sqlite-configuration-and-migrations). For generic CRUD, follow the [feature guide](General-Structure.md#add-a-feature).
