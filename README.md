# DigitalHub .NET starter

A four-project .NET 10 Web API starter with EF Core 10 and SQLite.

## Run locally

Install a [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run these commands from the repository root.

```sh
dotnet dev-certs https --trust
dotnet tool restore
dotnet build
dotnet run --project WebApi
```

The Development API listens at `https://localhost:7080` and applies SQLite migrations on startup. Explore the [Swagger UI](https://localhost:7080/swagger) or view the [OpenAPI document](https://localhost:7080/openapi/v1.json).

### Authentication

Register and log in with a username and password. On Development startup, the API creates these demo accounts in a fresh database. [Development settings](WebApi/appsettings.Development.json)

| Username | Demo password |
| --- | --- |
| `demo.alice` | `Password123!Demo` |
| `demo.bob` | `Password123!Demo` |

If you previously seeded either account, sign in with its original password.

Login returns the user profile and sets a secure, HttpOnly cookie linked to a SQLite session. The session expires seven days after login. `GET /api/auth/me` returns the current profile, and `POST /api/auth/logout` ends the session immediately.

Before registration, login, or any other API write, get `data.csrfToken` from `GET /api/auth/csrf` and send it as the `X-XSRF-TOKEN` header. Fetch a fresh CSRF token after login or logout. For cross-origin Angular calls, use `withCredentials: true` and a configured same-site HTTPS origin so the browser sends both cookies.

When upgrading an existing database, apply the new migration and sign in again. The migration preserves user accounts.

### Frontend access

Development allows browser requests from `https://localhost` on ports `3000`, `4200`, and `5173`. Edit `Cors:AllowedOrigins` if your frontend uses a different HTTPS origin. Use the exact scheme, host, and port without a trailing slash. [Development settings](WebApi/appsettings.Development.json)

For deployments outside Development, the allowlist is empty by default. Set `Cors__AllowedOrigins__0` to your frontend origin, for example `https://app.example.com`. Use `Cors__AllowedOrigins__1` for a second origin.

### SQLite configuration and migrations

The default connection string in [WebApi/appsettings.json](WebApi/appsettings.json) creates `WebApi/digitalhub.db` when you apply the migrations. Set `ConnectionStrings__AppDb` to use another SQLite database. Ordinary relative database paths resolve from the API content root.

After changing the data model, generate a migration, review the generated migration and snapshot, and apply it.

```sh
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

## Add English and Arabic error translations

Error summaries and field details include both languages in a single response. Angular can select `messageEn` or `messageAr` at either level without sending `Accept-Language`.

1. Declare a stable key such as `public const string RecordEditLocked = "record_edit_locked";`. [ErrorKeys.cs](Core/Errors/ErrorKeys.cs)
2. Add both translations in one catalog entry. [ErrorMessages.cs](Core/Errors/ErrorMessages.cs)

   ```csharp
   [ErrorKeys.RecordEditLocked] = new(
       MessageEn: "This record is locked for editing.",
       MessageAr: "هذا السجل مقفل ولا يمكن تعديله."),
   ```

3. Throw the appropriate exception with the key, for example `new ConflictException(ErrorKeys.RecordEditLocked)`. Verify that a single error response includes the key and both translations.

For field validation messages, see the [translation guide](General-Structure.md#add-english-and-arabic-error-translations).

## Extend the starter

- **Core** holds entities, read and write models, filters, exceptions, and repository contracts. Inherit from `TransactionEntityBase` for a database-generated integer key or `TransactionEntityBaseString` for a string key supplied at creation. Configure string keys with `ValueGeneratedNever()` and assign them in the feature's create mapping.
- **Services** owns filter and sort rules, projections, write mappings, and business validation. Derive from `GenericService` for common CRUD. Its bulk methods accept explicit IDs and versions on updates and save the batch as a single unit. Register each feature service in `ServiceExtensions`.
- **Infrastructure** owns EF Core mappings, SQLite, auditing, and migrations. Add a `DbSet` and an `IEntityTypeConfiguration<T>` per feature. Use plain table names and configure foreign keys and delete behavior in the entity mapping. The context writes UTC audit times and a new version for each persisted change. Audit actor IDs come from the authenticated principal when available.
- **WebApi** composes the projects, binds HTTP requests, and maps errors. A concrete controller sets its route and uses the same key type throughout the controller and service.

See [General-Structure.md](General-Structure.md) for the full project layout and feature development workflow.
