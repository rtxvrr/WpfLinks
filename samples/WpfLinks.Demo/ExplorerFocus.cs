// SPDX-License-Identifier: MPL-2.0
using System.Windows;

namespace WpfLinks.Demo;

public partial class ExplorerWindow
{
    private string? focusId;
    private bool focusQueued;
    internal (int Direct, int Descendants, int Hidden) FocusCounts { get; private set; }

    private void Focus_Click(object sender, RoutedEventArgs e)
    {
        if (focusId != null)
        {
            ClearFocusFilter();
            return;
        }
        if (Results.SelectedItem is not Match record)
            return;
        var link = record.Link;
        var id = FocusSide.SelectedIndex is 1 or 3 ? link.Target : link.Source;
        if (FocusSide.SelectedIndex >= 2 && !groups.ContainsKey(id))
            id = Ancestors(id).FirstOrDefault()?.Id ?? id;
        FocusOn(id);
    }

    private bool BelowFocus(string id) => Ancestors(id).Any(g => g.Id == focusId);

    private bool Incident(Link link) => link.Source == focusId || link.Target == focusId ||
        BelowFocus(link.Source) || BelowFocus(link.Target);

    internal void FocusOn(string id)
    {
        focusId = id;
        Links.SetFocusFilter(Surface, new Predicate<Link>(Incident));
        Links.RefreshFocus(Surface);
        FocusButton.Content = "Clear";
        FocusSide.IsEnabled = false;
        FocusSummary.Visibility = Visibility.Visible;
        CountIncident();
    }

    internal void ClearFocusFilter()
    {
        focusId = null;
        Links.SetFocusFilter(Surface, null);
        FocusSide.IsEnabled = true;
        FocusButton.Content = "Focus";
        FocusSummary.Visibility = Visibility.Collapsed;
    }

    private void QueueFocusCount()
    {
        if (focusId == null || focusQueued)
            return;
        focusQueued = true;
        Dispatcher.InvokeAsync(() =>
        {
            focusQueued = false;
            if (focusId != null)
                CountIncident();
        }, System.Windows.Threading.DispatcherPriority.ContextIdle);
    }

    private void CountIncident()
    {
        int direct = 0, descendants = 0;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var link in Connections)
        {
            if (link.Source == focusId || link.Target == focusId)
                ++direct;
            else if (BelowFocus(link.Source) || BelowFocus(link.Target))
                ++descendants;
            else
                continue;
            ids.Add(link.Source);
            ids.Add(link.Target);
        }
        int hidden = ids.Count(id => id != VisibleParent(id) || !Links.IsEndpointVisible(Surface, id));
        FocusCounts = (direct, descendants, hidden);
        FocusSummary.Text = $"{focusId} · {direct} direct · {descendants} below · {hidden} hidden ends";
    }
}
