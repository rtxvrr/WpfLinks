// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace WpfLinks;

public static partial class Links
{

    /// <summary>Identifies the <see cref="GetActivationKey"/> attached property.</summary>
    public static readonly DependencyProperty ActivationKeyProperty = DependencyProperty.RegisterAttached(
        "ActivationKey", typeof(Key), typeof(Links),
        new PropertyMetadata(Key.None),
        value => value is Key k && Enum.IsDefined(typeof(Key), k) && k != Key.Escape);

    /// <summary>Gets the extra key to hold at mouse down, or Key.None for modifiers only.</summary>
    public static Key GetActivationKey(FrameworkElement element) => (Key)element.GetValue(ActivationKeyProperty);

    /// <summary>Sets the extra key to hold at mouse down, or Key.None for modifiers only.</summary>
    public static void SetActivationKey(FrameworkElement element, Key value) => element.SetValue(ActivationKeyProperty, value);

    /// <summary>Identifies the <see cref="GetDragButton"/> attached property.</summary>
    public static readonly DependencyProperty DragButtonProperty = DependencyProperty.RegisterAttached(
        "DragButton", typeof(MouseButton), typeof(Links),
        new PropertyMetadata(MouseButton.Left),
        value => value is MouseButton button && Enum.IsDefined(typeof(MouseButton), button));

    /// <summary>Gets the mouse button that starts a link.</summary>
    public static MouseButton GetDragButton(FrameworkElement element) => (MouseButton)element.GetValue(DragButtonProperty);

    /// <summary>Sets the mouse button that starts a link.</summary>
    public static void SetDragButton(FrameworkElement element, MouseButton value) => element.SetValue(DragButtonProperty, value);

    /// <summary>Identifies the <see cref="GetShape"/> attached property.</summary>
    public static readonly DependencyProperty ShapeProperty = DependencyProperty.RegisterAttached(
        "Shape", typeof(LinkShape), typeof(Links),
        new PropertyMetadata(LinkShape.Bezier, StyleChanged),
        value => value is LinkShape shape && Enum.IsDefined(typeof(LinkShape), shape));

    /// <summary>Gets the default route for links and the preview.</summary>
    public static LinkShape GetShape(FrameworkElement element) => (LinkShape)element.GetValue(ShapeProperty);

    /// <summary>Sets the default route for links and the preview.</summary>
    public static void SetShape(FrameworkElement element, LinkShape value) => element.SetValue(ShapeProperty, value);

    /// <summary>Identifies the <see cref="GetStroke"/> attached property.</summary>
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.RegisterAttached(
        "Stroke", typeof(Brush), typeof(Links),
        new PropertyMetadata(Brushes.RoyalBlue, StyleChanged),
        value => value is Brush);

    /// <summary>Gets the default stroke brush.</summary>
    public static Brush GetStroke(FrameworkElement element) => (Brush)element.GetValue(StrokeProperty);

    /// <summary>Sets the default stroke brush.</summary>
    public static void SetStroke(FrameworkElement element, Brush value) => element.SetValue(StrokeProperty, value);

    /// <summary>Identifies the <see cref="GetThickness"/> attached property.</summary>
    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.RegisterAttached(
        "Thickness", typeof(double), typeof(Links),
        new PropertyMetadata(2.25, StyleChanged),
        value => value is double d && d > 0 && Compatibility.IsFinite(d));

    /// <summary>Gets the default line width in device-independent units.</summary>
    public static double GetThickness(FrameworkElement element) => (double)element.GetValue(ThicknessProperty);

    /// <summary>Sets the default line width in device-independent units.</summary>
    public static void SetThickness(FrameworkElement element, double value) => element.SetValue(ThicknessProperty, value);

    /// <summary>Identifies the <see cref="GetCurvature"/> attached property.</summary>
    public static readonly DependencyProperty CurvatureProperty = DependencyProperty.RegisterAttached(
        "Curvature", typeof(double), typeof(Links),
        new PropertyMetadata(0.42, StyleChanged),
        value => value is double d and >= 0 and <= 1);

    /// <summary>Gets the Bézier handle length relative to distance, from 0 to 1.</summary>
    public static double GetCurvature(FrameworkElement element) => (double)element.GetValue(CurvatureProperty);

    /// <summary>Sets the Bézier handle length relative to distance, from 0 to 1.</summary>
    public static void SetCurvature(FrameworkElement element, double value) => element.SetValue(CurvatureProperty, value);

    private static void StyleChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        Session(sender)?.RefreshStyle();

    internal static bool MatchesGesture(FrameworkElement host, MouseButton button, ModifierKeys modifiers,
        Func<Key, bool> isPressed)
    {
        if (button != GetDragButton(host) || modifiers != GetModifiers(host))
            return false;
        var key = GetActivationKey(host);
        return key == Key.None || isPressed(key);
    }
}
