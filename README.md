# UserManagementWebApi

## Purpose

UserManagementWebApi is an ASP.NET Core Web API for TechHive Solutions HR and IT teams to create, view, update, and delete user records.

## Technologies

- C# and ASP.NET Core on .NET 9
- In-memory storage behind an `IUserService` abstraction (no external database required)
- Swagger/OpenAPI for interactive API testing
- Data annotation validation on request models
- Custom middleware for error handling, token authentication, and request logging

## Authentication

Every endpoint except `/swagger` and `/openapi` requires a bearer token.

```bash
curl http://localhost:5009/api/users \
  -H "Authorization: Bearer hr-department-token-2026"
```

| Token | Client | Role |
| --- | --- | --- |
| `hr-department-token-2026` | HR Department | `hr` |
| `it-department-token-2026` | IT Department | `it` |

A missing, malformed, or unrecognised token returns `401 Unauthorized` with a `WWW-Authenticate: Bearer` header. In Swagger UI, click **Authorize** and paste the token without the `Bearer` prefix.

> These are demonstration tokens for coursework. Real credentials belong in user secrets or environment variables, not in source control.

## Endpoints

| Method | Route | Result |
| --- | --- | --- |
| GET | `/api/users` | Returns all users |
| GET | `/api/users/{id}` | Returns one user, or `404 Not Found` |
| POST | `/api/users` | Creates a user and returns `201 Created` with a `Location` header |
| PUT | `/api/users/{id}` | Updates a user and returns `200 OK` with the updated record |
| DELETE | `/api/users/{id}` | Deletes a user and returns `204 No Content` |

### Request body

POST and PUT take the same shape:

```json
{
  "firstName": "Thura",
  "lastName": "Kyaw",
  "email": "thura.kyaw@techhive.com",
  "department": "Finance"
}
```

### Validation rules

- `firstName` and `lastName` — required, 2 to 50 characters
- `email` — required, valid email address, maximum 256 characters, unique across users (case-insensitive)
- `department` — required, 2 to 100 characters

All four fields are trimmed before validation runs, so whitespace padding cannot satisfy a minimum length. Invalid requests return `400 Bad Request` listing every field that failed. A duplicate email returns `409 Conflict`.

### Error responses

Every error returns the same RFC 7807 shape, produced by a custom `ProblemDetailsFactory` so that controller results, automatic model validation, and both middleware components stay consistent:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "User not found.",
  "status": 404,
  "detail": "User with id 999 was not found.",
  "instance": "/api/users/999",
  "error": "User not found.",
  "traceId": "00-746b84fe12642202c0cc32adc90eb29e-75fb868ed25dccc3-00"
}
```

Unhandled exceptions are logged in full on the server and returned as a generic `500` with no stack trace.

## Middleware pipeline

Registered in this order, because each component wraps everything after it:

```csharp
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<TokenAuthenticationMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
```

1. **Error handling** runs outermost so it catches exceptions from every later component.
2. **Token authentication** rejects bad tokens before any real work happens, and logs each rejection with the method, path, source IP, and reason.
3. **Request logging** runs after authentication so each entry can name the calling department instead of recording every request as anonymous.

The logging middleware records the HTTP method, request path, response status code, and elapsed time for every request, correlated by an `X-Correlation-ID` taken from the request or generated per request and echoed back in the response:

```
Request review-001 GET /api/users received from ::1 for HR Department.
Response review-001 GET /api/users completed with 200 in 0 ms.
```

## Run Locally

From the project directory:

```bash
dotnet restore
dotnet build
dotnet run
```

The API listens on `http://localhost:5009` by default. Open `http://localhost:5009/swagger` to test it interactively.

The port comes from the `Urls` setting in `appsettings.json` and can be overridden without a rebuild:

```bash
dotnet run --urls http://localhost:6000
```

Data is held in memory, so restarting the application resets the store to the two seeded users.

## NuGet Packages Added

- Microsoft.AspNetCore.OpenApi 9.0.19
- Swashbuckle.AspNetCore.Swagger 9.0.6
- Swashbuckle.AspNetCore.SwaggerGen 9.0.6
- Swashbuckle.AspNetCore.SwaggerUI 9.0.6

## Microsoft Copilot Usage

Microsoft Copilot was used across all three phases of this project.

**Scaffolding and CRUD.** Copilot generated the initial project structure, the `Program.cs` boilerplate, the `User` model, and the five CRUD actions in `UsersController`. Its first draft stored users in a static list inside the controller and returned raw objects; this was reworked into an injected `IUserService` with proper status codes — `CreatedAtAction` for POST so a `Location` header is sent, and `NoContent()` for DELETE.

**Debugging.** Copilot was asked pointed questions about code that already existed, which surfaced several real defects:

- *"Is this check-then-create pattern safe when two requests arrive at the same time?"* identified a time-of-check-to-time-of-use race. The duplicate-email check and the insert were separate operations, so concurrent POSTs with the same address could all pass the check. The check now runs inside `InMemoryUserService` under the same lock as the write, making the two steps atomic.
- *"Can any input pass these DataAnnotations and still violate the rule after trimming?"* revealed that validation ran against the raw value while trimming happened afterwards, so `"a "` satisfied the two-character minimum and was stored as `"a"`. Trimming moved into the property setters in `UpsertUserRequest`.
- *"How should an ASP.NET Core Web API handle unhandled exceptions without leaking stack traces?"* produced the `ErrorHandlingMiddleware` design, including the `Response.HasStarted` guard that rethrows rather than attempting to rewrite a response already on the wire.

**Middleware.** Copilot drafted all three middleware components and explained the registration order in terms of the wrapping model. A follow-up question — *"is string comparison safe for secret comparison?"* — replaced `==` with `CryptographicOperations.FixedTimeEquals`, since `==` short-circuits on the first differing character and leaks how much of a guessed token is correct. Copilot also suggested the `WWW-Authenticate: Bearer` header that RFC 9110 requires on a 401.

**What still required review.** Copilot answers locally and does not reason about how components interact. Its logging middleware read the status code in a `finally` block, which is correct in isolation but wrong once an error handler wraps it — the exception passes through before the status is set to 500, so faulted requests were logged as `200`. The fix was an explicit `catch` that logs the faulted outcome and rethrows. Copilot also generated hardcoded tokens without noting they should not be committed.

All resulting code was verified with `dotnet build` and endpoint tests covering every CRUD path, invalid input, non-existent IDs, wrong content types, all authentication failure modes, and eight concurrent duplicate creates.
