# DigitalHub .NET starter

A four-project .NET 10 Web API with EF Core and SQLite. The Books feature is a working example with no seed data.

## Run locally

Install a [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run these commands from the repository root.

```sh
dotnet tool restore
dotnet build
dotnet ef database update --project Infrastructure --startup-project WebApi
dotnet run --project WebApi
```

The development profile listens on [localhost:5080](http://localhost:5080/openapi/v1.json). The database defaults to `WebApi/digitalhub.db`. Set `ConnectionStrings__AppDb` to override the connection string. Relative database paths resolve from the API content root. Apply migrations explicitly before running against a new database.

The sample endpoints are anonymous. Configure authentication and authorization before exposing a derived API publicly.

## Books API

| Method | Path | Behavior |
| --- | --- | --- |
| GET | `/api/books` | Filter by `title` or `author` with case-sensitive substring matching |
| GET | `/api/books/lookup` | Return the paged ID and title projection |
| GET | `/api/books/{id}` | Read one book |
| POST | `/api/books` | Create a book and return `201 Created` with its URL |
| PUT | `/api/books/{id}?version=<version>` | Replace the editable fields |
| DELETE | `/api/books/{id}?version=<version>` | Delete the record and return `200 OK` |

Send `{"title":"Dune","author":"Frank Herbert"}` as JSON when creating or updating a book. Use the latest `data.version` on updates and deletes. Stale versions return `409 Conflict` with `error.messageKey` set to `stale_version`.

List and lookup accept `pageNumber`, `pageSize`, `orderBy` (`id`, `title`, or `author`), and `sortDir` (`asc` or `desc`). Pages default to 10 items ordered by ascending ID and are capped at 100. The payload includes `data.list` and `data.paginationInfo`.

### Response format

Successful API responses contain `data` and `error: null`. A successful delete has `data: null`. Error responses keep their HTTP status and return `data: null` with an `error` object.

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

Send `Accept-Language: ar` for Arabic errors. English is the default, including for unsupported languages. `error.messageKey` stays the same across translations. Validation errors can also include `error.details`, a map of field names to message arrays.

Add new error keys to `Core/Errors/ErrorKeys.cs` and translations to `Core/Errors/ErrorMessages.resx` and `ErrorMessages.ar.resx`. When adding a language, register its UI culture in `WebApi/Program.cs` and add the corresponding resource file.

## Extend the starter

- **Core** holds entities, read and write models, filters, exceptions, and repository contracts. Inherit from `TransactionEntityBase` for a database-generated integer key or `TransactionEntityBaseString` for a string key supplied at creation. Configure string keys with `ValueGeneratedNever()` and assign them in the feature's create mapping.
- **Services** owns filter and sort rules, projections, write mappings, and business validation. Derive from `GenericService` for common CRUD. Its bulk methods accept explicit IDs and versions on updates and save the batch as a single unit. Register each feature service in `ServiceExtensions`.
- **Infrastructure** owns EF Core mappings, SQLite, auditing, and migrations. Add a `DbSet` and an `IEntityTypeConfiguration<T>` per feature. Use plain table names and configure foreign keys and delete behavior in the entity mapping. The context writes UTC audit times and a new version for each persisted change. Audit actor IDs come from the authenticated principal when available.
- **WebApi** composes the projects, binds HTTP requests, and maps errors. A concrete controller sets its route and uses the same key type throughout the controller and service.

After changing the data model, generate and apply a migration.

```sh
dotnet ef migrations add YourMigration --project Infrastructure --startup-project WebApi --output-dir Persistence/Migrations
dotnet ef database update --project Infrastructure --startup-project WebApi
```

See [General-Structure.md](General-Structure.md) for the original architecture reference. The Books implementation shows the SQLite mappings and the current service and API contracts.
