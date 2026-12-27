// SPDX-License-Identifier: MPL-2.0
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WpfLinks.Experimental;

namespace WpfLinks.Demo;

public partial class MazePage : UserControl
{
    internal Link Item { get; } = new Link("A", "B").WithPorts("out", "in");
    internal Task Latest { get; private set; } = Task.CompletedTask;
    internal ObstaclePath? Path { get; private set; }
    internal int Applied { get; private set; }
    internal int Discarded { get; private set; }

    private CancellationTokenSource? active;
    private TaskCompletionSource? held;
    internal bool Holding => held != null;
    private RouteRequest? accepted;
    private int revision;

    public MazePage()
    {
        InitializeComponent();
        Links.SetConnections(Host, [Item]);
        Links.SetValidator(Host, _ => LinkValidation.Reject("fixture", "This example has one fixed route."));
        Links.SetStyleResolver(Host, _ => new LinkAppearance
        {
            Dashed = Path?.Status != ObstacleStatus.Found,
            EndMarker = LinkMarker.Arrow
        });
        Routing.SetBuilder(Host, (_, request) => request == accepted ? Path?.Points : null);
        Routing.SetClearance(Host, 16);
        Block.Checked += ChangeCorridor;
        Block.Unchecked += ChangeCorridor;
        Expire.Checked += Retry;
        Expire.Unchecked += Retry;
        Move.ValueChanged += (_, _) => { Shift.X = Move.Value; QueueSearch(); };
        Host.SizeChanged += (_, _) => QueueSearch();
        Loaded += Retry;
        Unloaded += (_, _) => { Cancel(); Release(); };
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        QueueSearch();
    }

    private void ChangeCorridor(object sender, RoutedEventArgs e)
    {
        Grid.SetRow(Middle, Block.IsChecked == true ? 0 : 1);
        Grid.SetRowSpan(Middle, Block.IsChecked == true ? 3 : 2);
        QueueSearch();
    }

    private void Retry(object sender, RoutedEventArgs e) => QueueSearch();

    private void Cancel()
    {
        revision++;
        active?.Cancel();
        active?.Dispose();
        active = null;
    }

    private void QueueSearch(bool hold = false)
    {
        Cancel();
        if (!IsLoaded)
            return;
        Path = null;
        accepted = null;
        Routing.Invalidate(Host, Item);
        Status.Text = "Finding a clear path…";
        active = new CancellationTokenSource();
        Latest = Compute(revision, active.Token, hold);
    }

    private Rect[] Walls() => new[] { First, Middle, Last }
        .Select(wall => new Rect(wall.TranslatePoint(default, Host), wall.RenderSize)).ToArray();

    private async Task Compute(int version, CancellationToken token, bool hold)
    {
        await Dispatcher.Yield(DispatcherPriority.Loaded);
        if (version != revision || !IsLoaded || Routing.GetRequest(Host, Item) is not { } request)
        {
            Discarded++;
            return;
        }
        var budget = Expire.IsChecked == true ? TimeSpan.Zero : TimeSpan.FromMilliseconds(50);
        var obstacles = Walls();
        var clock = Stopwatch.StartNew();
        var answer = await Task.Run(() => ObstacleRouter.Find(request, obstacles, budget,
            () => token.IsCancellationRequested));
        if (hold && held == null && !token.IsCancellationRequested && IsLoaded)
        {
            held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Hold.Content = "Release reply";
            Status.Text = "Result held · change the wall, then release the reply";
            await held.Task;
        }
        if (version != revision || !IsLoaded || request != Routing.GetRequest(Host, Item) ||
            !obstacles.SequenceEqual(Walls()))
        {
            Discarded++;
            if (hold && IsLoaded)
                Detail.Text = $"Ignored obsolete request {version}. The current route is unchanged. Total discarded: {Discarded}.";
            if (version == revision && IsLoaded)
                QueueSearch();
            return;
        }
        Path = answer;
        if (answer.Status == ObstacleStatus.Found)
            accepted = request;
        Applied++;
        Routing.Invalidate(Host, Item);
        Status.Text = answer.Status switch
        {
            ObstacleStatus.Found => $"Clear path · {answer.Points.Count} bends · {request.Clearance:0} DIP clearance",
            ObstacleStatus.Blocked => "Blocked · no open corridor",
            ObstacleStatus.TimedOut => "Time limit reached · no search result",
            _ => answer.Status.ToString()
        };
        Detail.Text = $"Request {version}   ·   {clock.Elapsed.TotalMilliseconds:0.00} ms including dispatch" +
            $"   ·   {budget.TotalMilliseconds:0} ms search budget   ·   {Discarded} obsolete requests discarded";
    }

    private void HoldReply(object sender, RoutedEventArgs e)
    {
        if (Holding)
            Release();
        else
            QueueSearch(hold: true);
    }

    private void Release()
    {
        held?.TrySetResult();
        held = null;
        Hold.Content = "Hold reply";
    }

    private void RunBurst(object sender, RoutedEventArgs e)
    {
        for (int i = 0; i < 24; i++)
            Move.Value = i % 2 == 0 ? 34 : -32;
    }
}
