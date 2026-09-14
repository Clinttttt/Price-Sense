using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Behaviors;
using PriceSense.Api.Domain;
using PriceSense.Api.Domain.Common;
using PriceSense.Api.Domain.Errors;
using PriceSense.Api.Extensions;
using PriceSense.Api.Infrastructure.Authentication;
using PriceSense.Api.Infrastructure.Persistence;

namespace PriceSense.Api.Features.Commodities.Update;

public sealed record Command(
    int CommodityId,
    string Name,
    CommodityCategory Category,
    string DefaultUnit,
    bool IsActive) : ICommand;

/// <summary>
/// Validates the bound body. The endpoint filter inspects the arguments model binding produced, so
/// the validator must target <see cref="UpdateCommodityRequest"/> rather than the command the
/// endpoint assembles from it.
/// </summary>
internal sealed class Validator : AbstractValidator<UpdateCommodityRequest>
{
    public Validator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(120);
        RuleFor(request => request.DefaultUnit).NotEmpty().MaximumLength(20);
        RuleFor(request => request.Category).IsInEnum();
    }
}

internal sealed class Handler(AppDbContext dbContext) : ICommandHandler<Command>
{
    public async Task<Result> Handle(Command command, CancellationToken cancellationToken)
    {
        Commodity? commodity = await dbContext.Commodities
            .FirstOrDefaultAsync(candidate => candidate.Id == command.CommodityId, cancellationToken);

        if (commodity is null)
        {
            return Result.Failure(CommodityErrors.NotFound(command.CommodityId));
        }

        // The code is intentionally not editable: it is the key imports match on, so changing it
        // would silently break every future upload that still uses the old value.
        commodity.Update(command.Name, command.Category, command.DefaultUnit, command.IsActive);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("/api/commodities/{commodityId:int}", async (
                int commodityId,
                UpdateCommodityRequest request,
                ICommandHandler<Command> handler,
                CancellationToken cancellationToken) =>
            {
                var command = new Command(
                    commodityId,
                    request.Name,
                    request.Category,
                    request.DefaultUnit,
                    request.IsActive);

                Result result = await handler.Handle(command, cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("UpdateCommodity")
            .WithTags("Commodities")
            .RequireAuthorization(Policies.ManageData)
            .AddEndpointFilter<ValidationFilter<UpdateCommodityRequest>>()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();
}

/// <summary>
/// The request body. Separate from <see cref="Command"/> because the identifier comes from the route
/// rather than the payload, and a client should not be able to disagree with the URL about which row
/// it is editing.
/// </summary>
public sealed record UpdateCommodityRequest(
    string Name,
    CommodityCategory Category,
    string DefaultUnit,
    bool IsActive);
