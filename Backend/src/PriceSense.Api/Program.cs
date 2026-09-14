using System.Text.Json.Serialization;
using PriceSense.Api.DependencyInjection;
using PriceSense.Api.Extensions;
using PriceSense.Api.Middleware;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddPersistence(builder.Configuration)
    .AddApiAuthentication(builder.Configuration)
    .AddApiCors(builder.Configuration, builder.Environment)
    .AddOpenApi()
    .AddProblemDetails()
    .AddExceptionHandler<GlobalExceptionHandler>()
    .AddHealthChecks();

// Enums travel as names, not ordinals. "VeryHigh" is self-describing in a response and, more
// importantly, reordering an enum can no longer silently change what a stored or cached payload
// means to a client.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

WebApplication app = builder.Build();

await app.InitializeDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Exception handling is registered first so it wraps everything after it, and authentication runs
// before authorization.
app.UseExceptionHandler();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

// The whole routing section: every IEndpoint in the assembly, discovered at startup.
app.MapEndpoints();

await app.RunAsync();
