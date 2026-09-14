---
name: ps-slice
description: Add or modify a backend vertical slice in PriceSense.Api. Use when the task is a new API use case, endpoint, command, query, or handler. Enforces the folder-per-use-case layout, Result handling, error catalogs, and the verification gate.
metadata:
  version: "1.0.0"
---

# PriceSense — Add a backend slice

Target: `Backend/src/PriceSense.Api/`. Reference: `Docs/PriceSense_Development_Plan.md` §5, §8.

Task: $ARGUMENTS

## Procedure

1. **State the externally visible behaviour in one sentence** before writing code: the route, the
   HTTP verb, who may call it, and what it returns. If you cannot state it, the slice is not ready.

2. **Check plan §5** for the route. If the route is not in the table, add it there in the same
   change — the table is the API contract, and a route that only exists in code will be missed by
   the frontend.

3. **Create `Features/{Area}/{UseCase}/`** where `{UseCase}` is a verb or verb phrase: `Create`,
   `GetById`, `Search`, `ImportCsv`. Never a noun.

4. **Add only the files the slice needs**, with these exact names:

   | File | When | Visibility |
   |---|---|---|
   | `Command.cs` / `Query.cs` | always | `public sealed record` |
   | `Response.cs` | when the result is not a primitive | `public sealed record` |
   | `Validator.cs` | only for real request rules | `internal sealed` |
   | `Handler.cs` | always | `internal sealed` |
   | `Endpoint.cs` | always | `internal sealed` |

   The folder carries the use-case name, so the type is `Create.Command`, not
   `CreateCommodityCommand`. If the whole slice is under roughly 60 lines, put it in one
   `Slice.cs` inside the folder instead — four eight-line files is the failure mode of this layout.

5. **Command or query**: implements `ICommand<T>` or `IQuery<T>`. Transport-agnostic — no
   `HttpContext`, `ClaimsPrincipal`, `IFormFile`, `IResult`, or `ProblemDetails`. For uploads, bind
   `IFormFile` in the endpoint and hand the handler a stream plus metadata.

6. **Handler**: `internal sealed`, primary constructor, injects `AppDbContext` and — only if needed
   — `CurrentUser` and `TimeProvider`. Rules:
   - Return `Result.Failure(...)` for every expected failure. Never throw for a missing row, a
     conflict, or bad credentials.
   - Every error comes from `Domain/Errors/{Entity}Errors.cs`. If the code you need is not there,
     add it there — never inline an error string.
   - Reads: `AsNoTracking()`, `Where(...)`, then `Select` straight into the response type. Do not
     materialise entities to map them.
   - Pass `cancellationToken` to every async EF call.
   - Apply stable ordering before any pagination.
   - Analytics: call the pure functions in `Domain/Analytics/`. A handler may load points and shape
     a response, but must not compute a statistic inline.

7. **Endpoint**: `internal sealed class Endpoint : IEndpoint`. Inject the closed handler interface
   directly — there is no dispatcher. Then:
   - `.WithName(...)` unique, `.WithTags("{Area}")` matching siblings.
   - `.RequireAuthorization()` on every non-`GET`. A write without it is a defect.
   - `.AddEndpointFilter<ValidationFilter<Command>>()` if a validator exists.
   - `.Produces<T>(...)` and the `ProducesProblem` codes the handler can actually return.
   - `return result.ToHttpResult();` — never build an `IResult` by hand.

8. **Nothing shared gets edited.** Endpoints are discovered by assembly scan and handlers by the
   Scrutor scan in `DependencyInjection/ApplicationServices.cs`. If you find yourself editing a
   registration file, you have probably introduced a new concern — say so explicitly.

9. **Test**: `tests/PriceSense.Api.Tests/Features/{Area}/{UseCase}Tests.cs` — one level flatter than
   the source, so the test tree does not fill up with files called `HandlerTests.cs`.

10. **Verify**: `dotnet build` then `dotnet test` from `Backend/`. Do not report the slice as done
    until both pass.

## Reject these

- A slice referencing another slice or another feature. Route it through the database, a shared
  provider in `Infrastructure/`, or `Features/{Area}/Shared/`.
- A slice referencing `DependencyInjection/`. Constants belong in `Infrastructure/` or `Domain/`.
- A new interface with one implementation and no test fake.
- A generic repository, `IUnitOfWork`, `IApplicationDbContext`, or `IDateTimeProvider`.
- `CancellationToken.None` anywhere.
- A statistic computed inside a handler instead of `Domain/Analytics/`.
- A write endpoint without authorization.
