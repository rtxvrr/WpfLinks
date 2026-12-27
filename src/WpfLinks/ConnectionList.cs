// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows.Markup;

namespace WpfLinks.Experimental;

/// <summary>A concrete collection for declaring a small set of initial links in WPF markup.</summary>
public sealed class ConnectionList : ObservableCollection<Link> { }

/// <summary>Constructs one immutable connection inside a XAML connection list.</summary>
[MarkupExtensionReturnType(typeof(Link))]
public sealed class ConnectExtension : MarkupExtension
{
    /// <summary>Gets or sets the source endpoint ID.</summary>
    public string Source { get; set; } = "";

    /// <summary>Gets or sets the destination endpoint ID.</summary>
    public string Target { get; set; } = "";

    /// <summary>Gets or sets the source port name.</summary>
    public string? SourcePort { get; set; }

    /// <summary>Gets or sets the destination port name.</summary>
    public string? TargetPort { get; set; }

    /// <summary>Gets or sets the optional application ID.</summary>
    public string? Id { get; set; }

    /// <summary>Creates a link without retaining the XAML service provider.</summary>
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Link(Source, Target).WithPorts(SourcePort, TargetPort).WithId(Id);
}
