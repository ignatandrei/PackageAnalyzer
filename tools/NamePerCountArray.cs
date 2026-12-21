using System;
using System.Collections.Generic;
using System.Linq;

internal sealed record NamePerCount(string Name, long Count);

internal sealed record NamePerCountArray(NamePerCount[]? NamePerCounts, bool Descending)
{
    public static NamePerCountArray FromData<T>(
        IEnumerable<T> data,
        Func<T, string> nameSelector,
        Func<T, long> countSelector,
        bool descending)
    {
        var namePerCounts = data
            .Select(item => new NamePerCount(nameSelector(item), countSelector(item)))
            .ToArray();
        return new NamePerCountArray(namePerCounts, descending);
    }
}
