// SPDX-License-Identifier: MPL-2.0
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WpfLinks.Demo;

public partial class ApprovalPage : UserControl
{
    private sealed class EditCommand(Action<LinkEdit> apply) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => parameter is LinkEdit;
        public void Execute(object? parameter) => apply((LinkEdit)parameter!);
    }

    private readonly ObservableCollection<Link> display = [];
    private readonly LinkApprovals requests = new();
    private readonly LinkAppearance waiting = new()
    {
        Dashed = true, Stroke = Brushes.DarkGoldenrod, EndMarker = LinkMarker.Ring, Label = "Waiting"
    };
    private CancellationTokenSource lifetime = new();
    private long revision;
    private int sequence;
    internal LinkRequest? Pending => requests.Pending;
    internal List<Link> Saved { get; } = [];
    internal Task RaceTask { get; private set; } = Task.CompletedTask;

    public ApprovalPage()
    {
        InitializeComponent();
        Links.SetConnections(Host, display);
        Links.SetConnectionFilter(Host, link => Exists(new(link.Source, link.SourcePort)) &&
            Exists(new(link.Target, link.TargetPort)) && link.SourcePort == "out" && link.TargetPort == "in");
        Links.SetCreateCommand(Host, new EditCommand(edit => Start(edit.Proposed!)));
        Links.SetDeleteCommand(Host, new EditCommand(edit => Remove(edit.Original!)));
        Links.SetNewLinkId(Host, () => $"P{++sequence}");
        Links.SetStyleResolver(Host, link => ReferenceEquals(link, Pending?.Proposal) ? waiting : null);
        Links.AddEditRejectedHandler(Host, (_, _) => Record(Links.GetLastResult(Host)!.Message));
        Missing.Checked += ChangeTarget;
        Missing.Unchecked += ChangeTarget;
        Unloaded += (_, _) => { ResetTimers(); CancelPending(); };
        Reset_Click(this, new RoutedEventArgs());
    }

    private bool Exists(LinkAddress address) => address.Port switch
    {
        "out" => address.Id is "Mic" or "Desk" or "Aux",
        "in" => address.Id is "Main" or "Archive" || address.Id == "Preview" && Missing.IsChecked != true,
        _ => false
    };

    private void ChangeTarget(object sender, RoutedEventArgs e)
    {
        PreviewRow.Visibility = Missing.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
        ++revision;
        Record(Missing.IsChecked == true ? "Removed Preview." : "Restored Preview.");
    }

    private void ResetTimers()
    {
        lifetime.Cancel();
        lifetime.Dispose();
        lifetime = new CancellationTokenSource();
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        ResetTimers();
        requests.Cancel();
        ++revision;
        Missing.IsChecked = false;
        Saved.Clear();
        display.Clear();
        var original = new Link("Mic", "Main").WithPorts("out", "in");
        Saved.Add(original);
        display.Add(original);
        Log.Items.Clear();
        Record("The microphone route is saved. Select it while another request is pending.");
    }

    private void Record(string message)
    {
        Log.Items.Insert(0, message);
        if (Log.Items.Count > 60)
            Log.Items.RemoveAt(Log.Items.Count - 1);
        Approve.IsEnabled = Reject.IsEnabled = Cancel.IsEnabled = Pending != null;
        Counter.Text = $"Revision {revision}   ·   {Saved.Count} saved   ·   " +
            (Pending == null ? "Idle" : $"Waiting for {Pending.Proposal.Id}");
    }

    private void Start(Link link)
    {
        CancelPending();
        var request = requests.Begin(link, revision);
        display.Add(link);
        Record($"Sent {link.Id} at revision {revision} for {link.Source} → {link.Target}.");
        if (Automatic.IsChecked == true)
            _ = ReplyLater(request, 3000, lifetime.Token);
    }

    private void CancelPending()
    {
        if (Pending is not { } current)
            return;
        requests.Cancel();
        display.Remove(current.Proposal);
        Record($"Cancelled {current.Proposal.Id}.");
    }

    private void Remove(Link link)
    {
        if (ReferenceEquals(Pending?.Proposal, link))
        {
            CancelPending();
            return;
        }
        Saved.Remove(link);
        display.Remove(link);
        ++revision;
        Record("Deleted a saved route.");
    }

    private void Send_Click(object sender, RoutedEventArgs e) => SendRoute("Desk", "Preview");
    private void SendRoute(string from, string to) =>
        Links.Create(Host, new Link(from, to).WithPorts("out", "in").WithId($"P{++sequence}"));

    private void Resolve_Click(object sender, RoutedEventArgs e)
    {
        if (Pending is { } current)
            Reply(current, ReferenceEquals(sender, Approve));
    }

    internal void Reply(LinkRequest request, bool approved)
    {
        bool current = ReferenceEquals(request, Pending);
        var link = requests.Complete(request.Operation, approved, revision, Exists);
        if (link != null && new LinkBatch(Saved, [link]).Valid == 1)
        {
            Saved.Add(link);
            ++revision;
            Links.InvalidateStyle(Host, link);
            Record($"Approved {link.Id}. Saved once.");
            return;
        }
        if (current)
            display.Remove(request.Proposal);
        Record(!approved && current ? $"Rejected {request.Proposal.Id}." : $"Ignored stale reply for {request.Proposal.Id}.");
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => CancelPending();

    private void Revise_Click(object sender, RoutedEventArgs e)
    {
        ++revision;
        Record("The data changed. Previous approvals are obsolete.");
    }

    private async Task ReplyLater(LinkRequest request, int delay, CancellationToken token)
    {
        try
        {
            await Task.Delay(delay, token);
            if (!token.IsCancellationRequested)
                Reply(request, true);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private void Race_Click(object sender, RoutedEventArgs e)
    {
        Reset_Click(this, e);
        Automatic.IsChecked = false;
        SendRoute("Desk", "Preview");
        var first = Pending!;
        SendRoute("Aux", "Archive");
        var second = Pending!;
        RaceTask = Reverse(first, second, lifetime.Token);
    }

    private async Task Reverse(LinkRequest first, LinkRequest second, CancellationToken token)
    {
        await ReplyLater(second, 240, token);
        await ReplyLater(first, 240, token);
    }
}
