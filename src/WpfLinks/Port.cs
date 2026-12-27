// SPDX-License-Identifier: MPL-2.0
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfLinks;

/// <summary>A named connection point on the edge of a marked UI element.</summary>
public sealed class Port : Freezable
{
    /// <summary>Identifies the local port name.</summary>
    public static readonly DependencyProperty IdProperty =
        DependencyProperty.Register(nameof(Id), typeof(string), typeof(Port), new PropertyMetadata(""));

    /// <summary>Identifies a declared signal type for configuration diagnostics.</summary>
    public static readonly DependencyProperty DataTypeProperty =
        DependencyProperty.Register(nameof(DataType), typeof(string), typeof(Port));

    /// <summary>Gets or sets the type used by diagnostics in the absence of a host rule.
    /// Use Links.PortRules to enforce type constraints when the user edits a connection.</summary>
    public string? DataType { get => (string?)GetValue(DataTypeProperty); set => SetValue(DataTypeProperty, value); }

    /// <summary>Identifies the side in the owner's local coordinates.</summary>
    public static readonly DependencyProperty SideProperty =
        DependencyProperty.Register(nameof(Side), typeof(Dock), typeof(Port), new PropertyMetadata(Dock.Right),
            v => v is Dock side && Enum.IsDefined(typeof(Dock), side));

    /// <summary>Identifies the fractional position along the side.</summary>
    public static readonly DependencyProperty OffsetProperty =
        DependencyProperty.Register(nameof(Offset), typeof(double), typeof(Port), new PropertyMetadata(0.5),
            v => v is double d and >= 0 and <= 1);

    /// <summary>Identifies the radius in device-independent units.</summary>
    public static readonly DependencyProperty RadiusProperty =
        DependencyProperty.Register(nameof(Radius), typeof(double), typeof(Port), new PropertyMetadata(5.5),
            v => v is double d && d > 0 && Compatibility.IsFinite(d));

    /// <summary>Identifies an optional vector symbol for this port.</summary>
    public static readonly DependencyProperty SymbolProperty =
        DependencyProperty.Register(nameof(Symbol), typeof(Geometry), typeof(Port));

    /// <summary>Identifies the optional visual template for this port.</summary>
    public static readonly DependencyProperty TemplateProperty =
        DependencyProperty.Register(nameof(Template), typeof(DataTemplate), typeof(Port));

    /// <summary>Gets or sets the decorative template. Null uses the host default.
    /// The template receives this port as its data context.</summary>
    public DataTemplate? Template { get => (DataTemplate?)GetValue(TemplateProperty); set => SetValue(TemplateProperty, value); }

    /// <summary>Identifies the connector brush.</summary>
    public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(Port));

    /// <summary>Gets or sets the unique name within this element.</summary>
    public string Id { get => (string)GetValue(IdProperty); set => SetValue(IdProperty, value); }

    /// <summary>Gets or sets the edge of the element, defaulting to the right.</summary>
    public Dock Side { get => (Dock)GetValue(SideProperty); set => SetValue(SideProperty, value); }

    /// <summary>Gets or sets a fraction measured from the top or left corner.</summary>
    public double Offset { get => (double)GetValue(OffsetProperty); set => SetValue(OffsetProperty, value); }

    /// <summary>Gets or sets the visible radius.</summary>
    public double Radius { get => (double)GetValue(RadiusProperty); set => SetValue(RadiusProperty, value); }

    /// <summary>Gets or sets a brush. Null follows the host stroke.</summary>
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <summary>Gets or sets the port symbol. Its bounds fit the marker square. Null draws a circle.</summary>
    public Geometry? Symbol { get => (Geometry?)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }

    /// <inheritdoc />
    protected override Freezable CreateInstanceCore() => new Port();
}

/// <summary>Named connectors on one endpoint, with change notifications for XAML and bindings.</summary>
public sealed class PortCollection : FreezableCollection<Port>
{
    /// <inheritdoc />
    protected override Freezable CreateInstanceCore() => new PortCollection();
}

internal readonly record struct EndpointKey(string Id, string? Port);
