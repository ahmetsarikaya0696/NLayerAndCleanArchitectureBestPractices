# NLayer and Clean Architecture Best Practices

Two independent ASP.NET Core samples target **.NET 10 (C# 14)**:

- **Clean Architecture:** `API` → `Application` → `Domain`, with `Persistence`, `Caching`, and `Bus` supporting the API.
- **N-Layer Architecture:** `App.API` → `App.Services` → `App.Repositories`.

## Getting started

Install the .NET 10 SDK. `global.json` allows compatible .NET 10 SDK feature bands.

```bash
dotnet restore NLayerAndCleanArchitectureBestPractices.sln
dotnet build NLayerAndCleanArchitectureBestPractices.sln --configuration Release
dotnet test NLayerAndCleanArchitectureBestPractices.sln --configuration Release
dotnet run --project API/API.csproj
# or
dotnet run --project App.API/App.API.csproj
```

Configure SQL Server connections for each API; the Clean Architecture sample also uses RabbitMQ.

## Service result pattern

Both architectures expose `ServiceResult<T>` and `ServiceResult` as sealed-record based discriminated outcomes for .NET 10/C# 14.

- `Success(...)` / `SuccessAsCreated(...)`: returns `Succeeded` with the supplied data.
- `SuccessWithWarnings(data, warnings, message?)`: returns `Succeeded` **with one or more warnings**.
- `Warning(data, message)` and `Warning(message)`: compatibility factories that also return `Succeeded` (HTTP **200** by default). A generic warning without data has `HasData = false`.
- `Fail(...)`: returns `Failed` with errors, optionally including partial data.
- `IsSuccess` indicates the operation's outcome, while `MessageType` indicates how the message should be presented. A warning does not mean failure.
- Successful status codes must be 2xx; failed status codes must be 4xx/5xx. A warning cannot be sent with 204/205 because those responses cannot include warning bodies.

Example:

```csharp
var saved = ServiceResult<int>.Warning(42, "Saved, but email was not sent.");
// saved.IsSuccess == true
// saved.MessageType == MessageTypeEnum.Warning
// saved.Warnings == ["Saved, but email was not sent."]
```

Each API's `CustomBaseController` delegates HTTP conversion to `ServiceResultExtensions`. Existing HTTP properties `data` and `errorMessages` remain in the JSON response. The response additionally includes `message`, `isSuccess`, and `warnings`.

Call-site migration: `Warning(..., HttpStatusCode.BadRequest)` now fails fast; change these to a 2xx code or use `Fail(...)` for genuine failures. Public result properties are read-only; use factories rather than object initializers.

## Migration notes

- All nine production projects and the tests target `net10.0`.
- EF Core SQL Server, Design and Tools were aligned to `10.0.14`; existing EF migrations were preserved.
- Removed the mismatched `MassTransit.AspNetCore` 7.x package; `MassTransit.RabbitMQ` 8.x already supplies the `AddMassTransit` integration.
- AutoMapper and Swashbuckle are kept on their existing major versions to avoid unrelated breaking API upgrades.
- `FluentValidation.AspNetCore` has been patched to `11.3.1`, but is a legacy integration. Plan its removal in a separate change and move to explicit validation.
- Review EF Core 10 breaking changes and generate/review migrations against your own SQL Server before deploying. No database migrations were generated as part of the SDK upgrade.

GitHub Actions builds and runs regression tests on .NET 10.
