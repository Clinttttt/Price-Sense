using System.Reflection;
using FluentValidation;
using PriceSense.Api.Abstractions.Messaging;
using PriceSense.Api.Extensions;
using PriceSense.Api.Features.Benchmarks.SyncPsa;
using PriceSense.Api.Infrastructure.Authentication;

namespace PriceSense.Api.DependencyInjection;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        Assembly assembly = typeof(Program).Assembly;

        // includeInternalTypes is required, because validators are internal. Forgetting it fails
        // silently: the validation filter finds no validator, calls next, and every malformed
        // request succeeds.
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.AddEndpoints(assembly);

        // One registration covers every handler in the assembly, so adding a slice never touches
        // this file.
        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces().WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<>)), publicOnly: false)
                .AsImplementedInterfaces().WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(IQueryHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces().WithScopedLifetime());

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<PasswordHasher>();

        // PSA OpenSTAT rejects requests without a browser User-Agent, and a nine-year query is slow
        // enough that the default 100-second timeout is not generous — it is the floor.
        services.AddHttpClient<PsaOpenStatClient>(client =>
        {
            client.BaseAddress = new Uri("https://openstat.psa.gov.ph/");
            client.Timeout = TimeSpan.FromSeconds(120);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) " +
                "Chrome/131.0.0.0 Safari/537.36 PriceSense/1.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/csv");
        });

        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();

        return services;
    }
}
