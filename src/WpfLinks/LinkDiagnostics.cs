// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfLinks.Experimental;

/// <summary>A configuration finding. The message names the affected host or endpoint and a repair.</summary>
/// <param name="Code">Stable rule number.</param>
/// <param name="Message">Human-readable explanation.</param>
public readonly record struct LinkIssue(string Code, string Message);

/// <summary>On-demand checks of realized WPF endpoints. No subscriptions or layout passes are required.</summary>
public static class LinkDiagnostics
{
    /// <summary>Checks an application root and each independent host beneath it.</summary>
    public static ReadOnlyCollection<LinkIssue> Inspect(FrameworkElement root)
    {
        if (root == null)
            throw new ArgumentNullException(nameof(root));
        var issues = new List<LinkIssue>();
        var scopes = new List<Scope>();
        Scope? owner = null;
        var outer = Links.GetConnections(root) == null ? VisualTreeHelper.GetParent(root) : null;
        for (var parent = outer; parent != null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is FrameworkElement candidate && Links.GetConnections(candidate) != null)
            {
                owner = new Scope(candidate);
                scopes.Add(owner);
                break;
            }
        }
        Visit(root, owner);
        foreach (var scope in scopes)
            scope.Check(issues);
        return issues.AsReadOnly();

        void Visit(DependencyObject node, Scope? active)
        {
            if (node is not Visual || node is AdornerLayer)
                return;
            if (node is FrameworkElement host && Links.GetConnections(host) != null)
            {
                active = new Scope(host);
                scopes.Add(active);
            }
            else if (node is UIElement element && Links.GetId(element) is { Length: > 0 } id)
            {
                if (active == null)
                    issues.Add(new("WL003", $"'{id}' has no active host. Set Links.Connections on a common ancestor."));
                else
                    active.Add(element, id, issues);
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                Visit(VisualTreeHelper.GetChild(node, i), active);
        }
    }

    private sealed class Scope(FrameworkElement host)
    {
        private readonly Dictionary<string, UIElement?> owners = new(StringComparer.Ordinal);
        private readonly Dictionary<EndpointKey, string?> types = [];
        private readonly string name = string.IsNullOrEmpty(host.Name) ? host.GetType().Name : host.Name;

        internal void Add(UIElement element, string id, List<LinkIssue> issues)
        {
            if (!owners.TryAdd(id, element))
            {
                if (owners[id] != null)
                    issues.Add(new("WL001", $"'{id}' occurs twice in {name}. Give each endpoint a distinct Links.Id."));
                owners[id] = null;
                return;
            }
            if (Links.GetPorts(element) is not { } ports)
                return;
            foreach (var port in ports)
            {
                var key = new EndpointKey(id, port.Id);
                if (!types.TryAdd(key, port.DataType))
                {
                    types[key] = null;
                    issues.Add(new("WL004", $"'{id}' repeats port '{port.Id}' in {name}. Rename one port."));
                }
            }
        }

        internal void Check(List<LinkIssue> issues)
        {
            var rules = Links.GetPortRules(host);
            foreach (var link in Links.GetConnections(host)!)
            {
                if (link == null || Compatibility.IsBlank(link.Source) || Compatibility.IsBlank(link.Target))
                    continue;
                string? a = TypeOf(link.Source, link.SourcePort), b = TypeOf(link.Target, link.TargetPort);
                if (a == null || b == null || a == b)
                    continue;
                issues.Add(new("WL002", $"{name} connects '{link.Source}' ({a}) to '{link.Target}' ({b}). " +
                    "Choose ports of the same type."));
            }

            string? TypeOf(string id, string? port)
            {
                if (owners.TryGetValue(id, out var owner) && owner == null)
                    return null;
                return rules != null ? rules(id, port)?.Type : types.GetValueOrDefault(new EndpointKey(id, port));
            }
        }
    }
}
