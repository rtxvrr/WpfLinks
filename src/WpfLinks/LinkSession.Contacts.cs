// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Input;
using WpfLinks.Experimental;

namespace WpfLinks;

internal sealed partial class LinkSession
{
    private bool listening;
    private object? contact;
    private EndpointKey contactStart;
    private bool tapping;
    private bool releasing;
    internal bool HasContact => contact != null;

    internal void ListenForContacts(bool enable)
    {
        if (listening == enable)
            return;
        listening = enable;
        if (enable)
        {
            inputRoot.PreviewStylusDown += PenDown;
            inputRoot.PreviewStylusMove += PenMove;
            inputRoot.PreviewStylusUp += PenUp;
            host.LostStylusCapture += PenLost;
#if !NET35
            inputRoot.PreviewTouchDown += FingerDown;
            inputRoot.PreviewTouchMove += FingerMove;
            inputRoot.PreviewTouchUp += FingerUp;
            host.LostTouchCapture += FingerLost;
#endif
        }
        else
        {
            if (HasContact)
                Cancel();
            inputRoot.PreviewStylusDown -= PenDown;
            inputRoot.PreviewStylusMove -= PenMove;
            inputRoot.PreviewStylusUp -= PenUp;
            host.LostStylusCapture -= PenLost;
#if !NET35
            inputRoot.PreviewTouchDown -= FingerDown;
            inputRoot.PreviewTouchMove -= FingerMove;
            inputRoot.PreviewTouchUp -= FingerUp;
            host.LostTouchCapture -= FingerLost;
#endif
        }
    }

    internal bool IgnoreMouse(bool promoted) => HasContact || listening && promoted;

    internal PortHit? PickPreview(Point point) => HasContact ? Grip(point) : Pick(point);

    private PortHit? Grip(Point point)
    {
        if (!host.IsVisible || !host.IsEnabled || !host.IsHitTestVisible || !new Rect(host.RenderSize).Contains(point))
            return null;
        var top = Hit(point);
        if (top == null && !IsGap(point))
            return null;
        return overlay.PickPort(point, top, DirectInput.GetGripRadius(host));
    }

    internal bool StartContact(object device, Point point)
    {
        if (!listening || disposed || releasing || HasContact || capturing || dragging || KeyboardEditing ||
            Grip(point) is not { PortId: not null } hit || Links.GetId(hit.Owner) is not { } id)
            return false;
        var key = new EndpointKey(id, hit.PortId);
        if (overlay.VisibleEndpoint(key) != hit.Owner || disposed || HasContact || !listening)
            return false;
        ClearBodyPress();
        contact = device;
        contactStart = key;
        tapping = Links.GetTwoStep(host);
        inputRoot.PreviewKeyDown += ContactKey;
        if (window != null)
            window.Deactivated += ContactLost;
        if (!tapping)
        {
            draft = new LinkDraft(key);
            overlay.SetDraft(draft, point);
            Links.ClearResult(host);
        }
        return ReferenceEquals(device, contact);
    }

    internal bool MoveContact(object device, Point point)
    {
        if (device == null || !ReferenceEquals(device, contact))
            return false;
        if (!tapping)
            overlay.MovePreview(point);
        return true;
    }

    internal bool EndContact(object device, Point point)
    {
        if (!ReferenceEquals(device, contact))
            return false;
        var pending = draft;
        var hit = Grip(point);
        if (!ReferenceEquals(device, contact))
            return true;
        ReleaseContact();
        if (disposed || !ReferenceEquals(draft, pending))
            return true;
        if (hit is not { PortId: not null } end || Links.GetId(end.Owner) is not { } id)
            Cancel();
        else if (tapping)
        {
            var key = new EndpointKey(id, end.PortId);
            if (key == contactStart)
                Choose(key);
            else
                Cancel();
        }
        else if (pending != null)
            Submit(pending, end.Owner, new(id, end.PortId));
        return true;
    }

    private void ContactKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;
        Cancel();
        e.Handled = true;
    }

    private void ContactLost(object? sender, EventArgs e) => Cancel();

    private void ReleaseContact()
    {
        if (contact is not { } device)
            return;
        contact = null;
        inputRoot.PreviewKeyDown -= ContactKey;
        if (window != null)
            window.Deactivated -= ContactLost;
        releasing = true;
        try
        {
            if (device is StylusDevice pen && pen.Captured == host)
                pen.Capture(null);
#if !NET35
            if (device is TouchDevice touch && touch.Captured == host)
                touch.Capture(null);
#endif
        }
        finally { releasing = false; }
    }

    private void PenDown(object sender, StylusDownEventArgs e)
    {
#if !NET35
        // WPF can report the same finger first through the stylus pipeline.
        if (e.StylusDevice.TabletDevice.Type == TabletDeviceType.Touch)
            return;
#endif
        if (!StartContact(e.StylusDevice, e.GetPosition(host)))
            return;
        e.Handled = true;
        if (!e.StylusDevice.Capture(host))
            Cancel();
    }

    private void PenMove(object sender, StylusEventArgs e)
    {
        if (HasContact && MoveContact(e.StylusDevice, e.GetPosition(host)))
            e.Handled = true;
    }

    private void PenUp(object sender, StylusEventArgs e)
    {
        if (HasContact && EndContact(e.StylusDevice, e.GetPosition(host)))
            e.Handled = true;
    }

    private void PenLost(object sender, StylusEventArgs e)
    {
        if (ReferenceEquals(contact, e.StylusDevice) && e.StylusDevice.Captured != host)
            Cancel();
    }

#if !NET35
    private void FingerDown(object? sender, TouchEventArgs e)
    {
        if (!StartContact(e.TouchDevice, e.GetTouchPoint(host).Position))
            return;
        e.Handled = true;
        if (!e.TouchDevice.Capture(host))
            Cancel();
    }

    private void FingerMove(object? sender, TouchEventArgs e)
    {
        if (HasContact && MoveContact(e.TouchDevice, e.GetTouchPoint(host).Position))
            e.Handled = true;
    }

    private void FingerUp(object? sender, TouchEventArgs e)
    {
        if (HasContact && EndContact(e.TouchDevice, e.GetTouchPoint(host).Position))
            e.Handled = true;
    }

    private void FingerLost(object? sender, TouchEventArgs e)
    {
        if (ReferenceEquals(contact, e.TouchDevice) && e.TouchDevice.Captured != host)
            Cancel();
    }
#endif
}
