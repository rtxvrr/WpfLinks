// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks;

/// <summary>Controls which pairs can coexist in one host.</summary>
public enum LinkUniqueness
{
    /// <summary>Allow one link between two endpoints, regardless of direction.</summary>
    Undirected,
    /// <summary>Allow one link in each direction.</summary>
    Directed,
    /// <summary>Allow repeated pairs as distinct records. Non-null link IDs must still be unique.</summary>
    Parallel
}

/// <summary>Specifies which end of a new link a port can accept.</summary>
public enum PortDirection
{
    /// <summary>Accept either end.</summary>
    Any,
    /// <summary>Accept a target only.</summary>
    Input,
    /// <summary>Accept a source only.</summary>
    Output
}

/// <summary>Specifies what happens when a port has reached its limit.</summary>
public enum PortOverflow
{
    /// <summary>Leave the existing links in place.</summary>
    Reject,
    /// <summary>Allow creation to replace one existing link if that frees every required slot.</summary>
    Replace
}

/// <summary>Describes constraints for a logical endpoint, including a virtualized row.</summary>
public sealed class PortRule
{
    /// <summary>Creates a rule. A null type accepts any type and zero capacity is unlimited.</summary>
    public PortRule(PortDirection direction = PortDirection.Any, string? type = null, int capacity = 0,
        PortOverflow overflow = PortOverflow.Reject)
    {
        if (!Enum.IsDefined(typeof(PortDirection), direction))
            throw new ArgumentOutOfRangeException(nameof(direction));
        if (capacity < 0)
            throw new ArgumentOutOfRangeException(nameof(capacity));
        if (!Enum.IsDefined(typeof(PortOverflow), overflow))
            throw new ArgumentOutOfRangeException(nameof(overflow));
        Direction = direction;
        Type = type;
        Capacity = capacity;
        Overflow = overflow;
    }

    /// <summary>Gets the permitted direction.</summary>
    public PortDirection Direction { get; }
    /// <summary>Gets the optional case-sensitive type name.</summary>
    public string? Type { get; }
    /// <summary>Gets the combined incoming and outgoing limit, or zero for no limit.</summary>
    public int Capacity { get; }
    /// <summary>Gets the policy for a full port.</summary>
    public PortOverflow Overflow { get; }
}
