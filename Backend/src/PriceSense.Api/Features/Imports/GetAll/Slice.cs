using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Imports.GetAll;

public sealed record Query(int Page, int PageSize) : IQuery<PaginatedList<Response>>;

public sealed record Response(
    Guid Id,
    string FileName,
    string SourceProvider,
    string DatasetVersion,
    string Mode,
    string Status,
    DateOnly? CoverageStart,
    DateOnly? CoverageEnd,
    int TotalRows,
    int AcceptedRows,
    int RevisedRows,
    int DuplicateRows,
    int RejectedRows,
    string ChecksumSha256,
    string ImportedBy,
    DateTime ImportedAt,
    string? FailureReason);

internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, PaginatedList<Response>>
{
    private const int MaxPageSize = 100;

    public async Task<Result<PaginatedList<Response>>> Handle(Query query, CancellationToken cancellationToken)
    {
        int page = Math.Max(1, query.Page);
        int pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        PaginatedList<Response> results = await dbContext.DatasetImports
            .AsNoTracking()
            .OrderByDescending(import => import.ImportedAt)
            .ThenByDescending(import => import.Id)
            .Select(import => new Response(
                import.Id,
                import.FileName,
                import.SourceProvider,
                import.DatasetVersion,
                import.Mode.ToString(),
                import.Status.ToString(),
                import.CoverageStart,
                import.CoverageEnd,
                import.TotalRows,
                import.AcceptedRows,
                import.RevisedRows,
                import.DuplicateRows,
                import.RejectedRows,
                import.ChecksumSha256,
                import.ImportedBy,
                import.ImportedAt,
                import.FailureReason))
            .ToPaginatedListAsync(page, pageSize, cancellationToken);

        return Result<PaginatedList<Response>>.Success(results);
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/imports", async (
                int? page,
                int? pageSize,
                IQueryHandler<Query, PaginatedList<Response>> handler,
                CancellationToken cancellationToken) =>
            {
                Result<PaginatedList<Response>> result = await handler.Handle(
                    new Query(page ?? 1, pageSize ?? 25),
                    cancellationToken);

                return result.ToHttpResult();
            })
            .WithName("GetImports")
            .WithTags("Imports")
            // Provenance is part of the analytics story, so the list is readable without an account.
            .AllowAnonymous()
            .Produces<PaginatedList<Response>>();
}
