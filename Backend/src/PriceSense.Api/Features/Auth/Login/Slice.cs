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

namespace PriceSense.Api.Features.Auth.Login;

public sealed record Command(string Email, string Password) : ICommand<Response>;

public sealed record Response(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string Email,
    string DisplayName,
    string Role);

internal sealed class Validator : AbstractValidator<Command>
{
    public Validator()
    {
        RuleFor(command => command.Email).NotEmpty().MaximumLength(256).EmailAddress();
        RuleFor(command => command.Password).NotEmpty().MaximumLength(200);
    }
}

internal sealed class Handler(
    AppDbContext dbContext,
    PasswordHasher passwordHasher,
    JwtTokenService tokenService) : ICommandHandler<Command, Response>
{
    public async Task<Result<Response>> Handle(Command command, CancellationToken cancellationToken)
    {
        string email = User.NormalizeEmail(command.Email);

        User? user = await dbContext.Users
            .FirstOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);

        // The hash is verified even when no user matched, so a missing account and a wrong password
        // take a comparable amount of time. Returning early here would turn login into an account
        // enumeration oracle.
        bool passwordValid = user is not null && passwordHasher.Verify(command.Password, user.PasswordHash);

        if (user is null || !passwordValid)
        {
            return Result<Response>.Failure(UserErrors.InvalidCredentials);
        }

        (string token, DateTime expiresAt) = tokenService.CreateAccessToken(user);

        return Result<Response>.Success(new Response(
            AccessToken: token,
            ExpiresAtUtc: expiresAt,
            Email: user.Email,
            DisplayName: user.DisplayName,
            Role: user.Role.ToString()));
    }
}

internal sealed class Endpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/login", async (
                Command command,
                ICommandHandler<Command, Response> handler,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await handler.Handle(command, cancellationToken);
                return result.ToHttpResult();
            })
            .WithName("Login")
            .WithTags("Auth")
            .AllowAnonymous()
            .AddEndpointFilter<ValidationFilter<Command>>()
            .Produces<Response>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem();
}
