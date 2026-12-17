using System;
using System.Collections.Generic;
using System.Reflection;
using SharpQuest.Contracts;

namespace Capstone.Core;

[AttributeUsage(AttributeTargets.Property)]
public sealed class ShowAttribute : Attribute
{
    public string Label { get; }

    public ShowAttribute(string label)
    {
        Label = label;
    }
}

public static class ItemDescriber
{
    public static IReadOnlyList<DetailRow> Describe(object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var rows = new List<DetailRow>();
        foreach (var property in item.GetType().GetProperties())
        {
            if (property.GetIndexParameters().Length > 0)
                continue;

            var show = property.GetCustomAttribute<ShowAttribute>();
            if (show is null)
                continue;

            var value = property.GetValue(item)?.ToString() ?? "";
            rows.Add(new DetailRow(show.Label, value));
        }

        return rows;
    }
}
