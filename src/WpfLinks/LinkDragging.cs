// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks;

public static partial class Links
{
    /// <summary>Identifies the <see cref="GetAllowElementDrag"/> attached property.</summary>
    public static readonly DependencyProperty AllowElementDragProperty = DependencyProperty.RegisterAttached(
        "AllowElementDrag", typeof(bool), typeof(Links), new PropertyMetadata(false));

    /// <summary>Gets whether gestures on the body of a ported element use its nearest visible port.</summary>
    public static bool GetAllowElementDrag(FrameworkElement host) => (bool)host.GetValue(AllowElementDragProperty);

    /// <summary>Allows a drag to start or end on a ported element's body. A direct port hit takes priority.</summary>
    public static void SetAllowElementDrag(FrameworkElement host, bool value) =>
        host.SetValue(AllowElementDragProperty, value);
}
