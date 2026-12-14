# .NET 10 SQLite development guide

DigitalHub is a four-project ASP.NET Core Web API using EF Core 10 and SQLite. The Books feature demonstrates the generic repository, service, and controller from the database through the HTTP response.

## Run locally

From the repository root, use the .NET 10 SDK to restore the local EF Core tool, build the solution, and apply the checked-in migrations.

```sh
dotnet tool restore
dotnet build
dotnet ef database update --project Infrastructure --startup-project WebApi
dotnet run --project WebApi
```

The development profile serves the API at `http://localhost:5080`, Swagger UI at `/swagger`, and the OpenAPI document at `/openapi/v1.json`. The default database is `WebApi/digitalhub.db`. Override `ConnectionStrings:AppDb` with the `ConnectionStrings__AppDb` environment variable. Ordinary relative database paths resolve from the API content root. The Books endpoints are anonymous in the starter.

Configure `Cors:AllowedOrigins` for browser clients on a different origin. [Frontend access](README.md#frontend-access)

## Project structure

| Project | Responsibilities | Project references |
| --- | --- | --- |
| `Core` | Entities, DTOs, filters, repository contracts, exceptions, and error translations | None |
| `Infrastructure` | SQLite, EF Core mappings, repositories, auditing, and migrations | `Core` |
| `Services` | Business rules, mapping, query filters and sorting, and feature services | `Core` |
| `WebApi` | Controllers, request localization, dependency injection, and HTTP responses | `Core`, `Infrastructure`, `Services` |

### Add a feature

1. **Define the entity and key.** Put the entity under `Core/Entities/<Feature>/`. Use `TransactionEntityBase` for a database-generated integer ID or `TransactionEntityBaseString` for an application-assigned string ID. For string keys, set `ValueGeneratedNever()` in the EF mapping and assign the ID during creation. Carry the same key type through the repository, service, and controller.
2. **Define the models and filters.** Put the read and write DTOs under `Core/Models/<Feature>/` and the query model under `Core/FilterParamsModels/<Feature>/`. Implement `IEntityModel<TKey>` on the read DTO and expose `Version` for clients that edit or delete records. Put editable fields in the write DTO and derive the query model from `BaseFilterParams`. Add an optional lookup DTO when a smaller projection is useful. [Books models](Core/Models/Books) · [Book filters](Core/FilterParamsModels/Books/BookFilterParams.cs)
3. **Map the entity.** Add a `DbSet<TEntity>` to `ApplicationDbContext` and an `IEntityTypeConfiguration<TEntity>` under `Infrastructure/Persistence/Configuration/`. The context discovers configurations in the Infrastructure assembly. Use a plain SQLite table name and configure keys, relationships, indexes, and delete behavior for the feature. [DbContext](Infrastructure/Persistence/Data/ApplicationDbContext.cs) · [Book mapping](Infrastructure/Persistence/Configuration/BookConfiguration.cs)
4. **Implement and register the service.** Extend `IGenericService<TKey, TRead, TWrite, TFilter>` with feature-specific operations. Derive from `GenericService<TEntity, TKey, TRead, TWrite, TFilter>` and inject `IGenericRepository<TEntity, TKey>`. Supply a read projection and its compiled mapping, then implement `CreateEntity` and `ApplyUpdate`. Use `ValidateWriteAsync` for business rules and override `ApplyFilters` and `ApplySorting` for query options the feature supports. Register the interface and implementation with `AddScoped` in `ServiceExtensions`. [Book service](Services/Books/BookService.cs) · [Service registration](Services/DependencyInjection/ServiceExtensions.cs)
5. **Expose the controller.** Give the concrete controller an explicit route and derive it from `GenericBaseController<TKey, TRead, TWrite, TService, TFilter>` for CRUD. Wrap custom endpoint results with `ApiResponse<T>.Success(result)` and document the HTTP status and response type in OpenAPI metadata. Apply the feature's authorization policies in WebApi. [Books controller](WebApi/Controllers/Books/BooksController.cs) · [Generic controller](WebApi/Controllers/GenericBase/GenericBaseController.cs)
6. **Generate and apply a migration** when the persistence model changes. Review the generated migration and snapshot before applying it.

```sh
dotnet ef migrations add AddYourFeature --project Infrastructure --startup-project WebApi --output-dir Persistence/Migrations
dotnet ef database update --project Infrastructure --startup-project WebApi
```

### Reads, writes, and concurrency

- Keep filters and projections translatable to SQL. Read queries use no tracking and project into DTOs. Sort fields are explicitly allowed by the service. The repository adds the ID as a tie-breaker for paging.
- List and lookup actions accept `pageNumber`, `pageSize`, `orderBy`, and `sortDir`. The defaults are page 1, 10 items, and ascending ID. Page size is capped at 100. The Books feature supports sorting by `id`, `title`, or `author` and case-sensitive substring filters on `title` and `author`.
- `ApplicationDbContext` sets UTC audit timestamps and captures the authenticated actor ID when available. It generates a new `Guid` version for inserts and modified records. Creation audit fields are preserved on update.
- Send the current `data.version` in the `version` query parameter on updates and deletes. The service checks it, and EF Core checks the tracked version when saving. A stale write returns `409 Conflict` with `error.messageKey` set to `stale_version`.
- `CreateRangeAsync` and `UpdateRangeAsync` are service methods. Updates take an ID and version per item and reject duplicate IDs. The service saves the batch as one unit.

## HTTP response format

Both top-level properties are always present in JSON API responses.

| Outcome | HTTP status | `data` | `error` |
| --- | --- | --- | --- |
| Read or update | `200 OK` | DTO or page | `null` |
| Create | `201 Created` with a `Location` header | Created DTO | `null` |
| Delete | `200 OK` | `null` | `null` |
| Failure | Appropriate `4xx` or `5xx` | `null` | Error object |

A paged Books lookup returns the list and its pagination metadata.

```json
{
  "data": {
    "list": [{ "id": 1, "title": "Dune" }],
    "paginationInfo": { "currentPage": 1, "pageSize": 10, "totalPages": 1, "totalItems": 1 }
  },
  "error": null
}
```

An Arabic error for an unsupported sort field uses the same `messageKey` as its English equivalent.

```json
{
  "data": null,
  "error": {
    "messageKey": "invalid_sort_field",
    "message": "حقل الفرز المطلوب غير مدعوم.",
    "traceId": "00-0123456789abcdef0123456789abcdef-0123456789abcdef-00"
  }
}
```

`error.details` is optional and maps field names to arrays of validation messages. Use `messageKey` for client-side translation or behavior and `traceId` to correlate a response with server logs.

### Where errors are formatted

- Services throw exceptions from `Core/Exceptions/` for expected failures. `GlobalExceptionHandler` maps them to HTTP status codes, including `400` for `BusinessValidationException`, `404` for `NotFoundException`, and `409` for `ConflictException`. Unexpected exceptions return `500` with `internal_error` and a generic message. [Exception handler](WebApi/Middlewares/GlobalExceptionHandler.cs)
- Invalid request models use the shared response factory and return `400` with `validation_failed`. Status-code pages use the same factory for HTTP errors without a response body, such as an unmatched route or unsupported method. [Error response factory](WebApi/Responses/ApiErrorResponses.cs)

## Add English and Arabic error translations

The API selects the error language using `Accept-Language`. Use `en` for English or `ar` for Arabic. English is the default when the header is absent or has no supported match. Error responses identify the selected language in `Content-Language`. [Localization setup](WebApi/Program.cs)

### Add a business error

For example, a feature with a rule that prevents editing locked books can use a new conflict key.

1. Add a stable key to [ErrorKeys.cs](Core/Errors/ErrorKeys.cs).

   ```csharp
   public const string BookEditLocked = "book_edit_locked";
   ```

2. Add the English message to [ErrorMessages.resx](Core/Errors/ErrorMessages.resx).

   ```xml
   <data name="book_edit_locked" xml:space="preserve">
     <value>This book is locked for editing.</value>
   </data>
   ```

3. Add the Arabic message under the same resource name in [ErrorMessages.ar.resx](Core/Errors/ErrorMessages.ar.resx).

   ```xml
   <data name="book_edit_locked" xml:space="preserve">
     <value>هذا الكتاب مقفل ولا يمكن تعديله.</value>
   </data>
   ```

4. Throw the appropriate exception when the rule fails. The HTTP handler resolves the key in the request language.

   ```csharp
   throw new ConflictException(ErrorKeys.BookEditLocked);
   ```

5. Call the same endpoint with `Accept-Language: en` and `Accept-Language: ar`. Check that both responses have the same status and `messageKey`, and that the message and `Content-Language` match the request language.

You can exercise the current catalog with an invalid sort field.

```sh
curl -i -H "Accept-Language: en" "http://localhost:5080/api/books?orderBy=unsupported"
curl -i -H "Accept-Language: ar" "http://localhost:5080/api/books?orderBy=unsupported"
```

### Add a field validation message

For a validation attribute, add the same resource name to both catalogs and expose it as a public static string property on `ErrorMessages`. Set the attribute's `ErrorMessageResourceType` to `typeof(ErrorMessages)` and its `ErrorMessageResourceName` to the property name. Preserve the attribute's format placeholders in each language. The paging and Books DTOs show how to localize range, length, and required-field messages. [Validation resources](Core/Errors/ErrorMessages.cs) · [Paging filters](Core/FilterParamsModels/PagingAndSortingParams.cs) · [Book write model](Core/Models/Books/BookWriteModel.cs)

For another language, add `ErrorMessages.<culture>.resx` in `Core/Errors/` using the same keys and register the culture in `AddSupportedUICultures` in `WebApi/Program.cs`.

## Verify a feature

- Build the solution and apply migrations against a fresh SQLite database.
- Exercise create, read, list, update, and delete. Check paging, supported sort fields, and a stale update or delete.
- Check the `{data, error}` response for success and failure. Verify that a new translation key has entries in both catalogs and that validation field messages work in English and Arabic.
