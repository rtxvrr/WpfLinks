// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks;

/// <summary>A proposal sent to an asynchronous validator. Only the current request may commit.</summary>
public sealed class LinkRequest
{
    internal LinkRequest(Link proposal, long revision)
    {
        Proposal = proposal;
        Revision = revision;
        Operation = Guid.NewGuid();
    }

    /// <summary>Gets the correlation ID to include with the reply.</summary>
    public Guid Operation { get; }
    /// <summary>Gets the application's model revision at submission.</summary>
    public long Revision { get; }
    /// <summary>Gets the original proposal, including its endpoint and port IDs.</summary>
    public Link Proposal { get; }
}

/// <summary>Tracks the latest request for one editor. Use the owning UI thread for all calls.</summary>
public sealed class LinkApprovals
{
    /// <summary>Gets the active request, or null when the editor is idle.</summary>
    public LinkRequest? Pending { get; private set; }

    /// <summary>Supersedes any previous request without changing the model.</summary>
    public LinkRequest Begin(Link proposal, long revision) =>
        Pending = new LinkRequest(proposal ?? throw new ArgumentNullException(nameof(proposal)), revision);

    /// <summary>Invalidates a pending request, including any reply already queued by the server.</summary>
    public void Cancel() => Pending = null;

    /// <summary>Consumes a matching reply once. Returns the proposal only if approved, current and still addressable.
    /// The caller checks local rules and writes the record after this method returns.</summary>
    public Link? Complete(Guid operation, bool approved, long currentRevision, Func<LinkAddress, bool> exists)
    {
        if (exists == null)
            throw new ArgumentNullException(nameof(exists));
        if (Pending is not { } request || request.Operation != operation)
            return null;
        var link = request.Proposal;
        bool valid = approved && request.Revision == currentRevision &&
            exists(new LinkAddress(link.Source, link.SourcePort)) && exists(new LinkAddress(link.Target, link.TargetPort));
        if (!ReferenceEquals(Pending, request))
            return null;
        Pending = null;
        return valid ? link : null;
    }
}
