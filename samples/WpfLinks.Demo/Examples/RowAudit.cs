// SPDX-License-Identifier: MPL-2.0
namespace WpfLinks.Demo;

internal sealed record AuditRow(string Id, Link[] Routes, bool Conflict)
{
    internal bool Missing => Routes.Length == 0;
    internal bool Multiple => Routes.Length > 1 && Routes.Any(link => link.Target != Routes[0].Target);
    public string Name => Id;
    public string Problem => Missing ? "No target" : Multiple && Conflict ? "Multiple + rule" :
        Multiple ? "Multiple" : Conflict ? "Rule" : "OK";
}

internal static class RowAudit
{
    internal static AuditRow[] Check(IEnumerable<string> sourceIds, IEnumerable<Link> links, Predicate<Link> conflict)
    {
        var outgoing = links.ToLookup(link => link.Source, StringComparer.Ordinal);
        return sourceIds.Select(id =>
        {
            var routes = outgoing[id].ToArray();
            return new AuditRow(id, routes, routes.Any(link => conflict(link)));
        }).ToArray();
    }
}
