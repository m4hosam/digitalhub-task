# .NET 10 SQLite development guide

DigitalHub is a four-project ASP.NET Core Web API using EF Core 10 and SQLite.

## Run locally

From the `backend` directory, use the .NET 10 SDK to restore the local EF Core tool, build the solution, and start the API.

```sh
dotnet dev-certs https --trust
dotnet tool restore
dotnet build
dotnet run --project WebApi
```

The development profile serves the API at `https://localhost:7080`, Swagger UI at `/swagger`, and the OpenAPI document at `/openapi/v1.json`. Development startup applies migrations to the default database at `WebApi/digitalhub.db`. Override `ConnectionStrings:AppDb` with the `ConnectionStrings__AppDb` environment variable. Ordinary relative database paths resolve from the API content root.

Configure `Cors:AllowedOrigins` for browser clients on a different origin. [Frontend access](../README.md#frontend-access)

## Project structure

| Project | Responsibilities | Project references |
| --- | --- | --- |
| `Core` | Entities, DTOs, repository contracts, exceptions, and error translations | None |
| `Infrastructure` | SQLite, EF Core mappings, repositories, auditing, and migrations | `Core` |
| `Services` | Business rules and feature services | `Core` |
| `WebApi` | Controllers, request models, authentication, dependency injection, and HTTP responses | `Core`, `Infrastructure`, `Services` |

### Add a feature

The booking feature is the reference: [BookingService](Services/Bookings/BookingService.cs), [IBookingRepository](Core/Repositories/IBookingRepository.cs), [BookingRepository](Infrastructure/Repository/BookingRepository.cs), and the [controllers](WebApi/Controllers/Bookings/).

1. **Define the entity.** Put it under `Core/Entities/<Feature>/`. Derive from `AuditedEntity<TKey>` when the record needs creation and update audit fields, as `Booking` does with `AuditedEntity<int>`. Use a plain class for reference data such as `Room`.
2. **Define the response DTOs.** Put them under `Core/Models/<Feature>/`. Never return entities from controllers.
3. **Map the entity.** Add a `DbSet<TEntity>` to `ApplicationDbContext` and an `IEntityTypeConfiguration<TEntity>` under `Infrastructure/Persistence/Configuration/`. The context discovers configurations in the Infrastructure assembly. Use a plain SQLite table name and configure keys, relationships, indexes, and delete behavior for the feature. [DbContext](Infrastructure/Persistence/Data/ApplicationDbContext.cs)
4. **Add the repository.** Declare a feature-specific contract under `Core/Repositories/` and implement it under `Infrastructure/Repository/`. Read queries use no tracking and project into DTOs. Register it in [Infrastructure dependency injection](Infrastructure/DependencyInjection.cs).
5. **Add the service.** Put business rules in a service under `Services/<Feature>/` and register it in [ServiceExtensions](Services/DependencyInjection/ServiceExtensions.cs). Throw exceptions from `Core/Exceptions/` with an error key for expected failures.
6. **Expose the controller.** Keep it thin: bind and validate the request model, call the service, and wrap the result with `ApiResponse<T>.Success(result)`. Document the HTTP status and response type in OpenAPI metadata, and apply the feature's authorization.
7. **Generate and apply a migration** when the persistence model changes. Review the generated migration and snapshot before applying it.

```sh
dotnet ef migrations add AddYourFeature --project Infrastructure --startup-project WebApi --output-dir Persistence/Migrations
dotnet ef database update --project Infrastructure --startup-project WebApi
```

### Auditing and concurrency

- `ApplicationDbContext` sets UTC audit timestamps on `AuditedEntity` records and captures the authenticated user ID as `CreatedBy` and `UpdatedBy`. It generates a new `Guid` version for inserts and modified records. Creation audit fields are preserved on update.
- A new booking is checked for overlaps and inserted inside one SQLite write transaction, so concurrent requests for the same slot cannot both succeed.

## HTTP response format

Both top-level properties are always present in JSON API responses.

| Outcome | HTTP status | `data` | `error` |
| --- | --- | --- | --- |
| Read | `200 OK` | DTO or list | `null` |
| Create | `201 Created` | Created DTO | `null` |
| Delete | `200 OK` | `null` | `null` |
| Failure | Appropriate `4xx` or `5xx` | `null` | Error object |

A failure returns both languages with a single `messageKey`.

```json
{
  "data": null,
  "error": {
    "messageKey": "booking_overlap",
    "messageEn": "This room already has a booking that overlaps the requested time.",
    "messageAr": "يوجد حجز لهذه الغرفة يتداخل مع الوقت المطلوب.",
    "traceId": "00-0123456789abcdef0123456789abcdef-0123456789abcdef-00"
  }
}
```

`error.details` is optional. Each field maps to an array of validation messages, each with `messageEn` and `messageAr`. For example, a request without a title returns its message pair under the title field. Use `messageKey` for client-side behavior and `traceId` to correlate a response with server logs.

### Where errors are formatted

- Services throw exceptions from `Core/Exceptions/` for expected failures. `GlobalExceptionHandler` maps them to HTTP status codes, including `400` for `BusinessValidationException`, `404` for `NotFoundException`, and `409` for `ConflictException`. Unexpected exceptions return `500` with `internal_error` and a generic message. [Exception handler](WebApi/Middlewares/GlobalExceptionHandler.cs)
- Invalid request models use the shared response factory and return `400` with `validation_failed`. Status-code pages use the same factory for HTTP errors without a response body, such as an unmatched route or unsupported method. [Error response factory](WebApi/Responses/ApiErrorResponses.cs)

## Add English and Arabic error translations

The API returns `messageEn` and `messageAr` on both the error summary and each validation detail. Clients can switch languages locally. [Error response factory](WebApi/Responses/ApiErrorResponses.cs)

### Add a business error

For example, a feature with a rule that prevents editing locked records can use a new conflict key.

1. Add a stable key to [ErrorKeys.cs](Core/Errors/ErrorKeys.cs).

   ```csharp
   public const string RecordEditLocked = "record_edit_locked";
   ```

2. Add one entry with both language strings to the catalog. [ErrorMessages.cs](Core/Errors/ErrorMessages.cs)

   ```csharp
   [ErrorKeys.RecordEditLocked] = new(
       MessageEn: "This record is locked for editing.",
       MessageAr: "هذا السجل مقفل ولا يمكن تعديله."),
   ```

3. Throw the appropriate exception when the rule fails. The HTTP handler looks up both translations by key.

   ```csharp
   throw new ConflictException(ErrorKeys.RecordEditLocked);
   ```

4. Call the endpoint and check the status, `messageKey`, `messageEn`, and `messageAr` in the same response.

### Add a field validation message

For a validation attribute, add both templates in one catalog entry and expose the message through a public static string property on `ValidationMessages`. Use the property name as the catalog key. Set the attribute's `ErrorMessageResourceType` to `typeof(ValidationMessages)` and its `ErrorMessageResourceName` to the property name. Preserve format placeholders in both templates. [Error catalog](Core/Errors/ErrorMessages.cs) · [Validation messages](Core/Errors/ValidationMessages.cs)

Business rules that produce field-specific errors can pass an `IReadOnlyDictionary<string, ErrorTranslation[]>` to `BusinessValidationException`. The API uses the same field detail format for those errors. [BusinessValidationException](Core/Exceptions/BusinessValidationException.cs)

## Verify a feature

- Build the solution and apply migrations against a fresh SQLite database.
- Exercise each endpoint, including the failure cases for every business rule.
- Check the `{data, error}` response for success and failure. Verify that summaries and validation details contain both languages without an `Accept-Language` header.
