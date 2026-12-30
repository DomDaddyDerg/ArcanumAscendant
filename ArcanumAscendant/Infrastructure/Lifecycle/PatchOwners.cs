using System;
using System.Collections.Generic;

namespace ArcanumAscendant.Infrastructure.Lifecycle;

internal sealed class PatchOwners
{
    private readonly HashSet<object> owners =
        new(ReferenceEqualityComparer.Instance);

    public int Count => owners.Count;

    public bool Contains(object owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        return owners.Contains(owner);
    }

    public bool Add(object owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        return owners.Add(owner);
    }

    public bool Remove(object owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        return owners.Remove(owner);
    }

    public void Clear()
    {
        owners.Clear();
    }
}