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

namespace PriceSense.Api.Features.Commodities.Create;

public sealed record Command(
    string Code,
    string Name,
    CommodityCategory Category,
    string DefaultUnit) : ICommand<int>;

internal sealed class Validator : AbstractValidator<Command>
{
    public Validator()
    {
        RuleFor(command => command.Code).NotEmpty().MaximumLength(40);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
        RuleFor(command => command.DefaultUnit).NotEmpty().MaximumLength(20);
        RuleFor(command => command.Category).IsInEnum();
    }
}

internal sealed class Handler(AppDbContext dbContext, TimeProvider timeProvider)
    : ICommandHandler<Command, int>
{
    public async Task<Result<int>> Handle(Command command, CancellationToken cancellationToken)
    {
        string code = Commodity.Normalize(command.Code);

        bool codeTaken = await dbContext.Commodities
            .AnyAsync(commodity => commodity.Code == code, cancellationToken);

        if (codeTaken)
        {
            return Result<int>.Failure(CommodityErrors.DuplicateCode(code));
        }

        Commodity commodity = Commodity.Create(
            code,
            command.Name,
            command.Category,
            command.DefaultUnit,
            timeProvider.GetUtcNow().UtcDateTime);

        dbContext.Commodities.Add(commodity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<int>.Success(commodity.Id);
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/api/commodities", async (
                Command command,
                ICommandHandler<Command, int> handler,
                CancellationToken cancellationToken) =>
            {
                Result<int> result = await handler.Handle(command, cancellationToken);
                return result.ToCreatedResult(id => $"/api/commodities/{id}");
            })
            .WithName("CreateCommodity")
            .WithTags("Commodities")
            .RequireAuthorization(Policies.ManageData)
            .AddEndpointFilter<ValidationFilter<Command>>()
            .Produces<int>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem();
}
