# DigitalHub meeting room booking

The backend is an ASP.NET Core Web API targeting .NET 10 with EF Core and SQLite. The room and booking endpoints, database schema, and Angular frontend are pending.

## Run locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and run the API from the repository root.

```sh
dotnet run --project WebApi
```

The development profile listens on `http://localhost:5080`. Open [Swagger UI](http://localhost:5080/swagger) or the [OpenAPI document](http://localhost:5080/openapi/v1.json).

## Frontend access

Development allows browser requests from `http://localhost` and `http://127.0.0.1` on ports `3000`, `4200`, and `5173`. To use a different origin, add its exact scheme, host, and port without a trailing slash to `Cors:AllowedOrigins`. [Development settings](WebApi/appsettings.Development.json)

Outside Development, configure `Cors__AllowedOrigins__0` with the frontend origin. Use `Cors__AllowedOrigins__1` for a second origin.

## SQLite

The default connection string points to `WebApi/digitalhub.db`. Override it with `ConnectionStrings__AppDb`. Relative SQLite paths resolve from the API content root. Use a new database file if you have a local database from the previous starter. [API settings](WebApi/appsettings.json)

The first migration will be generated when the room and booking entities are added. See the [backend development guide](General-Structure.md) for migration commands and the API error format.
