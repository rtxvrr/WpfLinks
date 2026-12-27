// SPDX-License-Identifier: MPL-2.0
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WpfLinks.Demo;

// The experiment is confined to the two views in this demo. It never routes input to another HWND.
internal static class OverlayTrial
{
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativePoint(Point point)
    {
        public readonly int X = (int)Math.Round(point.X);
        public readonly int Y = (int)Math.Round(point.Y);
    }

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(NativePoint point);

    [DllImport("user32.dll")]
    private static extern nint GetWindow(nint window, uint command);

    private readonly record struct Neighbors(nint Above, nint Below)
    {
        internal static Neighbors Read(nint window, nint skip = 0)
        {
            nint Adjacent(uint cmd)
            {
                var item = GetWindow(window, cmd);
                return item != 0 && item == skip ? GetWindow(item, cmd) : item;
            }
            return new Neighbors(Adjacent(3), Adjacent(2));
        }
    }

    internal static bool ReceivesPointer(Handoff card) => card.Source is { } source &&
        WindowFromPoint(new NativePoint(card.ScreenPoint)) == source.Handle;

    internal static async Task<string> Compare(Window owner, Handoff local, Handoff remote)
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true")
            throw new InvalidOperationException("The overlay comparison requires the hosted test desktop.");
        if (local.Source is not { } left || remote.Source is not { } right || left == right)
            return "Open the popup or second window first.";
        var area = new Rect(owner.RenderSize);
        var a = local.ScreenPoint;
        var b = remote.ScreenPoint;
        if (!area.Contains(owner.PointFromScreen(a)) || !area.Contains(owner.PointFromScreen(b)) ||
            !ReceivesPointer(local) || !ReceivesPointer(remote) || !owner.IsActive)
            return "Overlay rejected. Both buttons must be unobstructed inside the active demo.";
        if (local.Scale != remote.Scale)
            return "Overlay rejected. The two endpoints use different DPI scales.";

        var focus = Keyboard.FocusedElement;
        var beforeLeft = Neighbors.Read(left.Handle);
        var beforeRight = Neighbors.Read(right.Handle);
        var bounds = Rect.Inflate(new Rect(a, b), 6, 6);
        var origin = left.CompositionTarget.TransformFromDevice.Transform(bounds.TopLeft);
        var window = new Window
        {
            Owner = owner, WindowStyle = WindowStyle.None, ShowActivated = false,
            ShowInTaskbar = false, AllowsTransparency = true, Background = Brushes.Transparent,
            IsHitTestVisible = false, Focusable = false, ResizeMode = ResizeMode.NoResize,
            Left = origin.X, Top = origin.Y, Width = bounds.Width / local.Scale, Height = bounds.Height / local.Scale
        };
        window.SourceInitialized += (_, _) => ((HwndSource)PresentationSource.FromVisual(window)).AddHook(HitTest);
        try
        {
            window.Show();
            var hwnd = new WindowInteropHelper(window).Handle;
            var p = window.PointFromScreen(a);
            var q = window.PointFromScreen(b);
            var view = new Rect(new Size(window.Width, window.Height));
            if (!view.Contains(p) || !view.Contains(q))
                return "Overlay rejected. The converted endpoints missed the test window.";
            window.Content = new Line { X1 = p.X, Y1 = p.Y, X2 = q.X, Y2 = q.Y,
                Stroke = Brushes.DarkOrange, StrokeThickness = 4, StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round };
            await Task.Delay(180);
            if (!window.IsVisible || local.Source != left || remote.Source != right ||
                local.ScreenPoint != a || remote.ScreenPoint != b)
                return "Overlay rejected. The view changed during the comparison.";
            bool stable = beforeLeft == Neighbors.Read(left.Handle, hwnd) &&
                beforeRight == Neighbors.Read(right.Handle, hwnd);
            bool focused = owner.IsActive && ReferenceEquals(focus, Keyboard.FocusedElement);
            bool pointer = ReceivesPointer(local) && ReceivesPointer(remote);
            if (!stable || !focused || !pointer)
                return $"Overlay rejected. Stable Z order {stable}, focus {focused}, pointer delivery {pointer}.";
            return "Overlay passed this sample only. Focus, neighboring order and both pointer targets stayed unchanged.";
        }
        finally
        {
            if (window.IsVisible)
                window.Close();
        }
    }

    private static nint HitTest(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message != 0x84) // WM_NCHITTEST
            return 0;
        handled = true;
        return -1; // HTTRANSPARENT, only for the test window on this dispatcher.
    }
}
