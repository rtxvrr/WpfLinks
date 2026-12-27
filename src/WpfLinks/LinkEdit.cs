// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;

namespace WpfLinks;

/// <summary>Identifies the requested operation, including creation that replaces an occupied port.</summary>
public enum LinkEditKind
{
    /// <summary>Add a link or replace the link occupying a port.</summary>
    Create,
    /// <summary>Remove one existing link.</summary>
    Delete,
    /// <summary>Replace an existing link at its original position.</summary>
    Reconnect
}

/// <summary>A validated change to one collection position. Commands receive this object as their parameter.</summary>
public sealed class LinkEdit
{
    internal LinkEdit(LinkEditKind kind, Link? original, Link? proposed, int index)
    {
        Kind = kind;
        Original = original;
        Proposed = proposed;
        Index = index;
    }

    /// <summary>Gets the operation requested by the caller.</summary>
    public LinkEditKind Kind { get; }
    /// <summary>Gets the exact record to remove or replace, or null for an append.</summary>
    public Link? Original { get; }
    /// <summary>Gets the new record, or null for a deletion.</summary>
    public Link? Proposed { get; }
    /// <summary>Gets the original collection position, or the expected count for an append.</summary>
    public int Index { get; }

    /// <summary>Applies one Add, Remove or Replace. Returns false if the expected position has changed.</summary>
    public bool ApplyTo(ObservableCollection<Link> links)
    {
        if (links == null)
            throw new ArgumentNullException(nameof(links));
        if (Original == null)
        {
            if (Index != links.Count)
                return false;
            links.Add(Proposed!);
        }
        else
        {
            if (Index >= links.Count || !ReferenceEquals(links[Index], Original))
                return false;
            if (Proposed == null)
                links.RemoveAt(Index);
            else
                links[Index] = Proposed;
        }
        return true;
    }
}

/// <summary>Describes the outcome of an edit or a preview check.</summary>
public sealed class LinkValidation
{
    private LinkValidation(bool allowed, string code, string message)
    {
        IsAllowed = allowed;
        Code = code;
        Message = message;
    }

    /// <summary>Gets the successful result, with an empty code and message.</summary>
    public static LinkValidation Allowed { get; } = new(true, "", "");

    /// <summary>Creates a rejection with a stable nonblank code and a display message.</summary>
    public static LinkValidation Reject(string code, string message)
    {
        if (Compatibility.IsBlank(code))
            throw new ArgumentException("A rejection code is required.", nameof(code));
        if (message == null)
            throw new ArgumentNullException(nameof(message));
        return new LinkValidation(false, code, message);
    }

    /// <summary>Gets whether the proposed operation is allowed.</summary>
    public bool IsAllowed { get; }
    /// <summary>Gets the machine-readable rejection code.</summary>
    public string Code { get; }
    /// <summary>Gets the display message supplied by the library or application.</summary>
    public string Message { get; }
}
