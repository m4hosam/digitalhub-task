# Backend development guide

## Project structure

| Project | Responsibilities |
| --- | --- |
| `Core` | Domain entities, request and response DTOs, and shared errors |
| `Services` | Booking rules and feature services |
| `Infrastructure` | SQLite, EF Core mappings, persistence, and migrations |
| `WebApi` | Controllers, dependency injection, OpenAPI, and HTTP error responses |

Use explicit controller actions for the assessment routes. Bind requests in the controller and delegate validation and booking operations to the service. Return DTOs to callers.

For the room list, `PagingParams` validates `pageNumber` and `pageSize`. It defaults to page 1 and 10 rooms per page, with a maximum of 100 rooms per page. Order the EF Core query by a stable key before applying `Skip` and `Take`, then return the room DTOs and totals in `PaginatedResult<RoomDto>`. [Paging parameters](Core/FilterParamsModels/PagingParams.cs) · [Paged response](Core/SharedModels/Response/PaginatedResult.cs)

## Database migrations

Add entity sets to `ApplicationDbContext` and put their `IEntityTypeConfiguration<T>` mappings under `Infrastructure/Persistence/Configuration`. Register the mappings in `OnModelCreating` with `ApplyConfigurationsFromAssembly`. [DbContext](Infrastructure/Persistence/Data/ApplicationDbContext.cs)

Once the room and booking entities are mapped, generate and review the initial migration and model snapshot. Apply the migration to a fresh SQLite database.

```sh
dotnet tool restore
dotnet ef migrations add InitialCreate --project Infrastructure --startup-project WebApi --output-dir Persistence/Migrations
dotnet ef database update --project Infrastructure --startup-project WebApi
```

## API errors

The exception handler maps `BusinessValidationException` to `400 Bad Request`, `NotFoundException` to `404 Not Found`, and `ConflictException` to `409 Conflict`. Invalid request models and HTTP errors without a response body use the same JSON format. [Exception handler](WebApi/Middlewares/GlobalExceptionHandler.cs) · [Error response factory](WebApi/Responses/ApiErrorResponses.cs)

Error responses include `data: null` and an `error` object. The Angular client can display `messageEn` or `messageAr` and use `messageKey` for programmatic handling. Use `traceId` to correlate a response with server logs.

```json
{
  "data": null,
  "error": {
    "messageKey": "not_found",
    "messageEn": "The requested resource was not found.",
    "messageAr": "لم يتم العثور على المورد المطلوب.",
    "traceId": "00-0123456789abcdef0123456789abcdef-0123456789abcdef-00"
  }
}
```

For a booking-specific error, add a stable key and both translations, then pass the key to the appropriate exception. The response can also include `error.details`, which maps field names to arrays of English and Arabic message pairs. For data annotations, set `ErrorMessageResourceType` to `typeof(ValidationMessages)` and `ErrorMessageResourceName` to the matching property name. `BusinessValidationException` accepts the same field detail format for service validation. [Error keys](Core/Errors/ErrorKeys.cs) · [Translation catalog](Core/Errors/ErrorMessages.cs) · [Validation messages](Core/Errors/ValidationMessages.cs)
