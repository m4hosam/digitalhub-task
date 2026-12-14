# DigitalHub .NET starter

A four-project .NET 10 Web API with EF Core 10 and SQLite. The Books feature is a working example with no seed data.

## Run locally

Install a [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run these commands from the repository root.

```sh
dotnet tool restore
dotnet build
dotnet ef database update --project Infrastructure --startup-project WebApi
dotnet run --project WebApi
```

The development API listens at `http://localhost:5080). Use [Swagger UI](http://localhost:5080/swagger) to explore and call the endpoints, or view the [OpenAPI document](http://localhost:5080/openapi/v1.json).

### Frontend access

Development allows browser requests from `http://localhost` and `http://127.0.0.1` on ports `3000`, `4200`, and `5173`. Edit `Cors:AllowedOrigins` if your frontend uses a different origin. Use the exact scheme, host, and port without a trailing slash. [Development settings](WebApi/appsettings.Development.json)

For deployments outside Development, the allowlist is empty by default. Set `Cors__AllowedOrigins__0` to your frontend origin, for example `https://app.example.com`. Use `Cors__AllowedOrigins__1` for a second origin.

### SQLite configuration and migrations

The default connection string in [WebApi/appsettings.json](WebApi/appsettings.json) creates `WebApi/digitalhub.db` when you apply the migrations. Set `ConnectionStrings__AppDb` to use another SQLite database. Ordinary relative database paths resolve from the API content root.

After changing the data model, generate a migration, review the generated migration and snapshot, and apply it.

```sh
dotnet ef migrations add YourMigration --project Infrastructure --startup-project WebApi --output-dir Persistence/Migrations
dotnet ef database update --project Infrastructure --startup-project WebApi
```

## Books API

The sample endpoints are anonymous. Configure authentication and authorization before exposing a derived API publicly.

| Method | Path | Behavior |
| --- | --- | --- |
| GET | `/api/books` | Filter by `title` or `author` with case-sensitive substring matching |
| GET | `/api/books/lookup` | Return the paged ID and title projection |
| GET | `/api/books/{id}` | Read one book |
| POST | `/api/books` | Create a book and return `201 Created` with its URL |
| PUT | `/api/books/{id}?version=<version>` | Replace the editable fields |
| DELETE | `/api/books/{id}?version=<version>` | Delete the record and return `200 OK` |

Send `{"title":"Dune","author":"Frank Herbert"}` as JSON when creating or updating a book. Use the latest `data.version` on updates and deletes. Stale versions return `409 Conflict` with `error.messageKey` set to `stale_version`.

List and lookup accept `pageNumber`, `pageSize`, `orderBy` (`id`, `title`, or `author`), and `sortDir` (`asc` or `desc`). The defaults are page 1, 10 items, and ascending ID. Page size is capped at 100.

## Response format

Every JSON API response includes both `data` and `error`. Successful responses set `error` to `null`. A successful delete returns `200 OK` with `{"data":null,"error":null}`.

A paged lookup returns its results and pagination metadata in `data`.

```json
{
  "data": {
    "list": [{ "id": 1, "title": "Dune" }],
    "paginationInfo": { "currentPage": 1, "pageSize": 10, "totalPages": 1, "totalItems": 1 }
  },
  "error": null
}
```

Failures keep their HTTP status and return `data: null` with an `error` object. Use `error.messageKey` for client-side handling and `error.traceId` to correlate the response with server logs. Validation errors can include `error.details`, a map of field names to message arrays.

```json
{
  "data": null,
  "error": {
    "messageKey": "record_not_found",
    "message": "The requested record was not found.",
    "traceId": "00-0123456789abcdef0123456789abcdef-0123456789abcdef-00"
  }
}
```

## Add English and Arabic error translations

Send `Accept-Language: en` for English or `Accept-Language: ar` for Arabic. English is the default when no supported language is requested. The error response identifies the selected language in `Content-Language`.

1. Declare a stable key such as `public const string BookEditLocked = "book_edit_locked";`. [ErrorKeys.cs](Core/Errors/ErrorKeys.cs)
2. Add the English resource entry. [ErrorMessages.resx](Core/Errors/ErrorMessages.resx)

   ```xml
   <data name="book_edit_locked" xml:space="preserve">
     <value>This book is locked for editing.</value>
   </data>
   ```

3. Add the Arabic entry with the same resource name and the value `هذا الكتاب مقفل ولا يمكن تعديله.`. [ErrorMessages.ar.resx](Core/Errors/ErrorMessages.ar.resx)
4. Throw the appropriate exception with the key, for example `new ConflictException(ErrorKeys.BookEditLocked)`. Verify that both languages return the same HTTP status and `messageKey` with translated text.

Try both languages with an existing error.

```sh
curl -i -H "Accept-Language: en" "http://localhost:5080/api/books?orderBy=unsupported"
curl -i -H "Accept-Language: ar" "http://localhost:5080/api/books?orderBy=unsupported"
```

For field validation and additional languages, see the [translation guide](General-Structure.md#add-english-and-arabic-error-translations).

## Extend the starter

- **Core** holds entities, read and write models, filters, exceptions, and repository contracts. Inherit from `TransactionEntityBase` for a database-generated integer key or `TransactionEntityBaseString` for a string key supplied at creation. Configure string keys with `ValueGeneratedNever()` and assign them in the feature's create mapping.
- **Services** owns filter and sort rules, projections, write mappings, and business validation. Derive from `GenericService` for common CRUD. Its bulk methods accept explicit IDs and versions on updates and save the batch as a single unit. Register each feature service in `ServiceExtensions`.
- **Infrastructure** owns EF Core mappings, SQLite, auditing, and migrations. Add a `DbSet` and an `IEntityTypeConfiguration<T>` per feature. Use plain table names and configure foreign keys and delete behavior in the entity mapping. The context writes UTC audit times and a new version for each persisted change. Audit actor IDs come from the authenticated principal when available.
- **WebApi** composes the projects, binds HTTP requests, and maps errors. A concrete controller sets its route and uses the same key type throughout the controller and service.

See [General-Structure.md](General-Structure.md) for the full project layout and feature development workflow.
