using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Imports.GetById;

public sealed record Query(Guid ImportId) : IQuery<Response>;

public sealed record RowError(int RowNumber, string Column, string RawValue, string Message);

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
    string? FailureReason,
    int ObservationsFromThisImport,
    IReadOnlyList<RowError> Errors);

internal sealed class Handler(AppDbContext dbContext) : IQueryHandler<Query, Response>
{
    public async Task<Result<Response>> Handle(Query query, CancellationToken cancellationToken)
    {
        Response? import = await dbContext.DatasetImports
            .AsNoTracking()
            .Where(candidate => candidate.Id == query.ImportId)
            .Select(candidate => new Response(
                candidate.Id,
                candidate.FileName,
                candidate.SourceProvider,
                candidate.DatasetVersion,
                candidate.Mode.ToString(),
                candidate.Status.ToString(),
                candidate.CoverageStart,
                candidate.CoverageEnd,
                candidate.TotalRows,
                candidate.AcceptedRows,
                candidate.RevisedRows,
                candidate.DuplicateRows,
                candidate.RejectedRows,
                candidate.ChecksumSha256,
                candidate.ImportedBy,
                candidate.ImportedAt,
                candidate.FailureReason,
                // The live count, which can differ from AcceptedRows if rows were later revised by
                // another import. That difference is exactly what an audit needs to see.
                candidate.Observations.Count,
                candidate.RowErrors
                    .OrderBy(error => error.RowNumber)
                    .Select(error => new RowError(
                        error.RowNumber,
                        error.ColumnName,
                        error.RawValue,
                        error.Message))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        return import is null
            ? Result<Response>.Failure(DatasetImportErrors.NotFound(query.ImportId))
            : Result<Response>.Success(import);
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/imports/{importId:guid}", async (
                Guid importId,
                IQueryHandler<Query, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(new Query(importId), cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("GetImportById")
            .WithTags("Imports")
            .AllowAnonymous()
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status404NotFound);
}
