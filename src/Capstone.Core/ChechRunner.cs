using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using SharpQuest.Contracts;

namespace Capstone.Core;

[AttributeUsage(AttributeTargets.Method)]
public sealed class CheckAttribute : Attribute
{
    public string? Skip { get; init; }
}

public static class CheckRunner
{
    public static IReadOnlyList<CheckResult> Run(Type fixture, Type marker)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(marker);

        if (!typeof(Attribute).IsAssignableFrom(marker))
            throw new ArgumentException("Marker must be an Attribute type.", nameof(marker));

        var results = new List<CheckResult>();
        var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

        foreach (var method in fixture.GetMethods(flags))
        {
            var attribute = method.GetCustomAttributes(marker, inherit: true).FirstOrDefault();
            if (attribute is null)
                continue;

            var skipReason = GetSkipReason(attribute);
            if (!string.IsNullOrWhiteSpace(skipReason))
            {
                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Skipped, skipReason));
                continue;
            }

            if (method.GetParameters().Length > 0)
            {
                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed, "Check method cannot take parameters."));
                continue;
            }

            try
            {
                object? instance = method.IsStatic ? null : Activator.CreateInstance(fixture);
                var returned = method.Invoke(instance, null);
                if (returned is Task task)
                {
                    task.GetAwaiter().GetResult();
                }

                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Passed, null));
            }
            catch (Exception ex)
            {
                while (ex is TargetInvocationException { InnerException: { } inner })
                {
                    ex = inner;
                }

                results.Add(new CheckResult(fixture.Name, method.Name, CheckOutcome.Failed, ex.Message));
            }
        }

        return results;
    }

    public static IReadOnlyList<CheckResult> RunAll(Assembly assembly, Type marker)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(marker);

        if (!typeof(Attribute).IsAssignableFrom(marker))
            throw new ArgumentException("Marker must be an Attribute type.", nameof(marker));

        var results = new List<CheckResult>();
        foreach (var type in assembly.GetTypes())
        {
            if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition)
                continue;

            results.AddRange(Run(type, marker));
        }

        return results;
    }

    private static string? GetSkipReason(object attribute)
    {
        var property = attribute.GetType().GetProperty("Skip");
        if (property?.PropertyType != typeof(string))
            return null;

        return property.GetValue(attribute) as string;
    }
}
