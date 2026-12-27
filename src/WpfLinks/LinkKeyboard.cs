// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;

namespace WpfLinks;

/// <summary>A logical element and optional port in one connection host.</summary>
/// <param name="Id">The element ID.</param>
/// <param name="Port">The port ID, or null for automatic attachment.</param>
public readonly record struct LinkAddress(string Id, string? Port = null);

public static partial class Links
{
    internal static readonly ReadOnlyCollection<LinkAddress> NoAddresses = new List<LinkAddress>().AsReadOnly();

    /// <summary>Returns visible sources, or eligible targets during a keyboard edit. Final validation runs on confirm.</summary>
    public static ReadOnlyCollection<LinkAddress> GetKeyboardChoices(FrameworkElement host) =>
        Session(host)?.KeyboardChoices() ?? NoAddresses;

    /// <summary>Starts a draft at a visible source without taking mouse capture or changing focus.</summary>
    public static bool BeginKeyboardEdit(FrameworkElement host, LinkAddress source) =>
        !Compatibility.IsBlank(source.Id) && Session(host)?.BeginKeyboard(new(source.Id, source.Port)) == true;

    /// <summary>Arms the source or destination of the selected record for replacement.</summary>
    public static bool BeginKeyboardReconnect(FrameworkElement host, bool moveSource) =>
        Session(host)?.BeginKeyboardReconnect(moveSource) == true;

    /// <summary>Previews a visible destination or clears the preview when given null.</summary>
    public static bool PreviewKeyboardTarget(FrameworkElement host, LinkAddress? address) =>
        Session(host)?.PreviewKeyboard(address) == true;

    /// <summary>Commits the pending keyboard edit after rechecking endpoint identity and the current rules.</summary>
    public static bool ConfirmKeyboardEdit(FrameworkElement host, LinkAddress target) =>
        !Compatibility.IsBlank(target.Id) && Session(host)?.ConfirmKeyboard(new(target.Id, target.Port)) == true;

    /// <summary>Gets whether the host has a keyboard draft. Use CancelEdit to discard it.</summary>
    public static bool IsKeyboardEditing(FrameworkElement host) => Session(host)?.KeyboardEditing == true;
}

internal sealed partial class LinkSession
{
    internal bool KeyboardEditing { get; private set; }

    internal ReadOnlyCollection<LinkAddress> KeyboardChoices() =>
        !disposed && (draft == null || KeyboardEditing) ? overlay.Choices(draft) : Links.NoAddresses;

    internal bool BeginKeyboard(EndpointKey key)
    {
        if (overlay.VisibleEndpoint(key) == null ||
            Links.GetPortRules(host)?.Invoke(key.Id, key.Port)?.Direction == PortDirection.Input)
            return false;
        return ArmKeyboard(new LinkDraft(key));
    }

    internal bool BeginKeyboardReconnect(bool moveSource)
    {
        if (!Links.GetAllowReconnect(host) || Links.GetSelectedLink(host) is not { } link)
            return false;
        var key = moveSource ? new EndpointKey(link.Target, link.TargetPort) : new EndpointKey(link.Source, link.SourcePort);
        return ArmKeyboard(new LinkDraft(key, link, moveSource));
    }

    private bool ArmKeyboard(LinkDraft edit)
    {
        if (disposed || draft != null || capturing || HasContact)
            return false;
        if (!overlay.StillValid(edit) || draft != null || disposed)
            return false;
        KeyboardEditing = true;
        draft = edit;
        if (window != null)
            window.Deactivated += Cancel;
        overlay.SetDraft(edit);
        Links.ClearResult(host);
        if (ReferenceEquals(edit, draft))
            Links.Pending(host, edit.Fixed);
        return ReferenceEquals(edit, draft);
    }

    internal bool PreviewKeyboard(LinkAddress? address)
    {
        if (!KeyboardEditing || draft is not { } edit)
            return false;
        EndpointKey? target = address is { } choice && !Compatibility.IsBlank(choice.Id)
            ? new EndpointKey(choice.Id, choice.Port) : null;
        if (target is { } key && overlay.VisibleEndpoint(key) == null || !ReferenceEquals(draft, edit))
            return false;
        overlay.SetKeyboardPreview(target);
        return true;
    }

    internal bool ConfirmKeyboard(EndpointKey target)
    {
        if (!KeyboardEditing || draft is not { } edit)
            return false;
        var endpoint = overlay.VisibleEndpoint(target);
        if (!ReferenceEquals(draft, edit))
            return false;
        if (endpoint != null)
            return Submit(edit, endpoint, target);
        Cancel();
        Links.Report(host, LinkValidation.Reject("missing-target", "The chosen port is no longer visible."));
        return false;
    }
}

internal sealed partial class LinkAdorner
{
    private EndpointKey? keyboardTarget;

    internal void SetKeyboardPreview(EndpointKey? key)
    {
        keyboardTarget = key;
        Schedule();
    }

    internal ReadOnlyCollection<LinkAddress> Choices(LinkDraft? edit)
    {
        EnsureFresh();
        var result = new List<LinkAddress>();
        var candidates = new List<EndpointKey>();
        foreach (var (id, element) in endpoints)
        {
            if (element == null)
                continue;
            if (Links.GetPorts(element) is { Count: > 0 } list)
            {
                foreach (var port in list)
                    if (!Compatibility.IsBlank(port.Id))
                        candidates.Add(new(id, port.Id));
            }
            else
                candidates.Add(new(id, null));
        }
        var filter = edit == null ? null : new LinkHints(host, edit.Original);
        var rules = Links.GetPortRules(host);
        foreach (var key in candidates)
        {
            if (VisibleEndpoint(key) == null)
                continue;
            if (edit != null)
            {
                var proposal = edit.Propose(key);
                if (proposal == edit.Original || !filter!.Check(proposal).IsAllowed)
                    continue;
            }
            else if (rules?.Invoke(key.Id, key.Port)?.Direction == PortDirection.Input)
                continue;
            result.Add(new(key.Id, key.Port));
        }
        return result.AsReadOnly();
    }

    private LinkRoute? KeyboardRoute(LinkDraft edit, EndpointKey target)
    {
        var key = projection.Project(edit.Fixed);
        var near = Resolve(key.Id);
        if (Resolve(target.Id) is not { } far)
            return null;
        var start = (key.Port != null ? ports.Find(key) :
            near is { } bounds ? Attachment.Automatic(bounds, far.Center) : null) ?? Boundary(key);
        if (start is not { } a)
            return null;
        var end = target.Port != null ? ports.Find(target) : Attachment.Automatic(far, a.Position);
        if (end is not { } b || a.Position == b.Position)
            return null;
        return LinkRoute.Create(edit.MovingSource ? b : a, edit.MovingSource ? a : b,
            edit.Original?.Shape ?? Links.GetShape(host), Links.GetCurvature(host), surface: host.RenderSize);
    }
}
