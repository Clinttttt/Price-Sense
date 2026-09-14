using System.Reflection;
using PriceSense.Api.Abstractions.Endpoints;
using PriceSense.Api.Abstractions.Messaging;

namespace PriceSense.Api.Tests.Architecture;

/// <summary>
/// The architecture is these tests; the folder layout is only its shadow.
/// </summary>
/// <remarks>
/// Dispatch and routing are resolved at runtime by an assembly scan, so a missing handler or a
/// skipped endpoint would otherwise surface as a request-time failure rather than a build error.
/// These tests are the only safety net available for that.
/// </remarks>
public sealed class ArchitectureTests
{
    private static readonly Assembly Api = typeof(IEndpoint).Assembly;

    private static IEnumerable<Type> ConcreteTypes =>
        Api.GetTypes().Where(type => type is { IsAbstract: false, IsInterface: false });

    [Fact]
    public void Domain_does_not_depend_on_Features_Infrastructure_or_the_web_stack()
    {
        // The whole point of Domain/Analytics being pure is that a statistic can be computed and
        // tested without a database or an HTTP context. A reference in the wrong direction here is
        // what erodes that first.
        string[] forbidden =
        [
            "PriceSense.Api.Features",
            "PriceSense.Api.Infrastructure",
            "PriceSense.Api.Behaviors",
            "PriceSense.Api.Middleware",
            "PriceSense.Api.DependencyInjection",
            "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore",
        ];

        var violations = new List<string>();

        foreach (Type type in Api.GetTypes()
                     .Where(type => type.Namespace?.StartsWith("PriceSense.Api.Domain", StringComparison.Ordinal) == true))
        {
            foreach (string reference in ReferencedNamespaces(type))
            {
                if (forbidden.Any(prefix => reference.StartsWith(prefix, StringComparison.Ordinal)))
                {
                    violations.Add($"{type.FullName} -> {reference}");
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void Analytics_types_expose_no_persistence_or_web_types()
    {
        var violations = new List<string>();

        foreach (Type type in Api.GetTypes()
                     .Where(type => type.Namespace == "PriceSense.Api.Domain.Analytics"))
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                IEnumerable<Type> signature = method
                    .GetParameters()
                    .Select(parameter => parameter.ParameterType)
                    .Append(method.ReturnType);

                foreach (Type used in signature)
                {
                    string name = used.Namespace ?? string.Empty;

                    if (name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ||
                        name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal))
                    {
                        violations.Add($"{type.Name}.{method.Name} -> {used.Name}");
                    }
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void Infrastructure_does_not_depend_on_Features()
    {
        var violations = new List<string>();

        foreach (Type type in Api.GetTypes()
                     .Where(type => type.Namespace?.StartsWith("PriceSense.Api.Infrastructure", StringComparison.Ordinal) == true))
        {
            violations.AddRange(ReferencedNamespaces(type)
                .Where(reference => reference.StartsWith("PriceSense.Api.Features", StringComparison.Ordinal))
                .Select(reference => $"{type.FullName} -> {reference}"));
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void No_slice_references_another_slice()
    {
        var violations = new List<string>();

        foreach (Type type in Api.GetTypes()
                     .Where(type => type.Namespace?.StartsWith("PriceSense.Api.Features.", StringComparison.Ordinal) == true))
        {
            string owner = SliceOf(type.Namespace!);

            foreach (string reference in ReferencedNamespaces(type)
                         .Where(reference => reference.StartsWith("PriceSense.Api.Features.", StringComparison.Ordinal)))
            {
                string target = SliceOf(reference);

                // A feature's own Shared folder is the one permitted sibling bucket.
                if (target != owner && !reference.EndsWith(".Shared", StringComparison.Ordinal))
                {
                    violations.Add($"{type.FullName} -> {reference}");
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void No_slice_references_the_registration_folder()
    {
        // Policy names, cache keys and constants belong in Infrastructure or Domain. A slice
        // reaching into DependencyInjection is how a registration file becomes load-bearing.
        var violations = new List<string>();

        foreach (Type type in Api.GetTypes()
                     .Where(type => type.Namespace?.StartsWith("PriceSense.Api.Features", StringComparison.Ordinal) == true))
        {
            violations.AddRange(ReferencedNamespaces(type)
                .Where(reference => reference.StartsWith("PriceSense.Api.DependencyInjection", StringComparison.Ordinal))
                .Select(reference => $"{type.FullName} -> {reference}"));
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_handler_is_internal()
    {
        Type[] handlers = [.. ConcreteTypes.Where(IsHandler)];

        Assert.NotEmpty(handlers);
        Assert.Empty(handlers.Where(type => type.IsPublic).Select(type => type.FullName));
    }

    [Fact]
    public void Every_endpoint_is_internal()
    {
        Type[] endpoints = [.. ConcreteTypes.Where(type => type.IsAssignableTo(typeof(IEndpoint)))];

        Assert.NotEmpty(endpoints);
        Assert.Empty(endpoints.Where(type => type.IsPublic).Select(type => type.FullName));
    }

    [Fact]
    public void Every_endpoint_is_sealed_and_discoverable()
    {
        Type[] endpoints = [.. ConcreteTypes.Where(type => type.IsAssignableTo(typeof(IEndpoint)))];

        Assert.Empty(endpoints.Where(type => !type.IsSealed).Select(type => type.FullName));

        // The scan requires a parameterless constructor to activate each endpoint as transient.
        Assert.Empty(endpoints
            .Where(type => type.GetConstructor(Type.EmptyTypes) is null)
            .Select(type => type.FullName));
    }

    [Fact]
    public void Every_command_and_query_has_exactly_one_handler()
    {
        Type[] messages = [.. Api.GetTypes().Where(IsMessage)];
        Type[] handlers = [.. ConcreteTypes.Where(IsHandler)];

        Assert.NotEmpty(messages);

        var unhandled = new List<string>();
        var ambiguous = new List<string>();

        foreach (Type message in messages)
        {
            int count = handlers.Count(handler => handler
                .GetInterfaces()
                .Any(contract => contract.IsGenericType
                                 && contract.GetGenericArguments().Contains(message)));

            if (count == 0)
            {
                unhandled.Add(message.FullName!);
            }
            else if (count > 1)
            {
                ambiguous.Add(message.FullName!);
            }
        }

        Assert.Empty(unhandled);
        Assert.Empty(ambiguous);
    }

    [Fact]
    public void No_command_or_query_exposes_a_web_or_persistence_type()
    {
        // Requests stay transport-agnostic: no HttpContext, IFormFile, IResult or DbContext.
        var violations = new List<string>();

        foreach (Type message in Api.GetTypes().Where(IsMessage))
        {
            foreach (PropertyInfo property in message.GetProperties())
            {
                string name = property.PropertyType.Namespace ?? string.Empty;

                if (name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) ||
                    name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ||
                    name.StartsWith("System.Security.Claims", StringComparison.Ordinal))
                {
                    violations.Add($"{message.Name}.{property.Name} -> {property.PropertyType.Name}");
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void Requests_and_responses_are_public_because_they_are_serialised()
    {
        Type[] messages = [.. Api.GetTypes().Where(IsMessage)];

        Assert.NotEmpty(messages);
        Assert.Empty(messages.Where(type => !type.IsPublic).Select(type => type.FullName));
    }

    private static bool IsMessage(Type type) =>
        type is { IsAbstract: false, IsInterface: false } &&
        type.GetInterfaces().Any(contract =>
            contract == typeof(ICommand) ||
            (contract.IsGenericType &&
             (contract.GetGenericTypeDefinition() == typeof(ICommand<>) ||
              contract.GetGenericTypeDefinition() == typeof(IQuery<>))));

    private static bool IsHandler(Type type) =>
        type.GetInterfaces().Any(contract => contract.IsGenericType &&
            contract.GetGenericTypeDefinition() is var definition &&
            (definition == typeof(ICommandHandler<>) ||
             definition == typeof(ICommandHandler<,>) ||
             definition == typeof(IQueryHandler<,>)));

    /// <summary>The feature-and-use-case portion of a namespace, e.g. <c>Commodities.Create</c>.</summary>
    private static string SliceOf(string @namespace)
    {
        string[] segments = @namespace["PriceSense.Api.Features.".Length..].Split('.');

        return segments.Length >= 2 ? $"{segments[0]}.{segments[1]}" : segments[0];
    }

    /// <summary>
    /// Namespaces a type mentions in its own surface: base type, interfaces, fields, properties,
    /// and method signatures. Not a full IL scan, but it catches the structural violations these
    /// rules exist to prevent.
    /// </summary>
    private static IEnumerable<string> ReferencedNamespaces(Type type)
    {
        var referenced = new List<Type>();

        if (type.BaseType is not null)
        {
            referenced.Add(type.BaseType);
        }

        referenced.AddRange(type.GetInterfaces());
        referenced.AddRange(type
            .GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Select(field => field.FieldType));
        referenced.AddRange(type
            .GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Select(property => property.PropertyType));

        foreach (MethodInfo method in type.GetMethods(
                     BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        {
            referenced.Add(method.ReturnType);
            referenced.AddRange(method.GetParameters().Select(parameter => parameter.ParameterType));
        }

        return referenced
            .SelectMany(Unwrap)
            .Select(candidate => candidate.Namespace)
            .Where(candidate => !string.IsNullOrEmpty(candidate))
            .Distinct()!;
    }

    /// <summary>Includes generic arguments, so <c>Task&lt;Result&lt;Foo&gt;&gt;</c> reveals Foo.</summary>
    private static IEnumerable<Type> Unwrap(Type type)
    {
        yield return type;

        if (!type.IsGenericType)
        {
            yield break;
        }

        foreach (Type argument in type.GetGenericArguments())
        {
            foreach (Type nested in Unwrap(argument))
            {
                yield return nested;
            }
        }
    }
}
