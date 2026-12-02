using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using TokenUsageTracker;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Never show the window: Loaded starts account polling and optional task recovery.
        var window = new MainWindow();
        int checks = 0;
        object Field(string name) => typeof(MainWindow).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
        void SetField(string name, object? value) => typeof(MainWindow).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(window, value);
        // Claude notices keep state in LocalAppData; point them at a temporary file so the checks never touch the real one.
        string noticeState = Path.Combine(Path.GetTempPath(), "WindowChecks-claude-resume-" + Guid.NewGuid() + ".json");
        SetField("notices", new ClaudeResumeNotices(noticeState));
        SetField("notifyResume", new Action<ClaudeInterruption>(_ => throw new Exception("Window checks must not show Claude notices")));
        void Call(string name, params object[] args) => typeof(MainWindow).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, args);
        void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
            checks++;
            Console.WriteLine("PASS " + message);
        }
        try
        {
            var settings = (WidgetSettings)Field("settings");
            // MainWindow loads the user's saved preferences; start from Codex so a saved Claude choice cannot hide Codex-only controls.
            settings.Provider = "Codex";
            settings.FullWidth = 350; settings.FullHeight = 400;
            settings.CompactWidth = 300; settings.CompactHeight = 150;
            Call("SetCompact", true, false);
            Check(window.Width == 300 && window.Height == 150, "Compact mode restores its custom dimensions");
            Call("SetCompact", false, false);
            Check(window.Width == 350 && window.Height == 400, "Full mode restores its independent custom dimensions");
            settings.CompactWidth = double.MaxValue; settings.CompactHeight = double.MaxValue;
            Call("SetCompact", true, false);
            Check(window.Width <= SystemParameters.VirtualScreenWidth && window.Height <= SystemParameters.VirtualScreenHeight,
                "Oversized saved dimensions cannot exceed the desktop");
            settings.CompactWidth = 300; settings.CompactHeight = 150;
            Call("SetCompact", true, false);
            var grip = (Thumb)window.FindName("ResizeHandle");
            grip.RaiseEvent(new DragDeltaEventArgs(-10000, -10000) { RoutedEvent = Thumb.DragDeltaEvent });
            Check(window.Width == 128 && window.Height == 60, "Dragging clamps single-provider Compact view to its ring minimum");
            grip.RaiseEvent(new DragDeltaEventArgs(20, 10) { RoutedEvent = Thumb.DragDeltaEvent });
            Check(window.Width == 148 && window.Height == 70, "Dragging can enlarge the widget again");
            grip.RaiseEvent(new DragDeltaEventArgs(-20, -10) { RoutedEvent = Thumb.DragDeltaEvent });

            var root = (FrameworkElement)window.Content;
            Rect Bounds(string name)
            {
                var control = (FrameworkElement)window.FindName(name);
                return control.TransformToAncestor(root).TransformBounds(new Rect(control.RenderSize));
            }
            void Render(string? file)
            {
                Call("UpdateResponsiveLayout");
                root.Measure(new Size(window.Width, window.Height));
                root.Arrange(new Rect(0, 0, window.Width, window.Height));
                root.UpdateLayout();
                Rect content = Bounds("LayoutGrid");
                var card = (System.Windows.Controls.Border)window.FindName("Card");
                double visibleBottom = window.Height - card.Margin.Bottom - card.BorderThickness.Bottom - card.Padding.Bottom;
                bool Visible(string name) => window.FindName(name) is FrameworkElement { Visibility: Visibility.Visible };
                var names = new List<string> { "Header" };
                if (Visible("PrimaryRing"))
                {
                    names.AddRange(new[] { "ModeButton", "OptionsButton", "PrimaryRing", "SecondaryRing" });
                    Check(Bounds("ResizeHandle").Right <= window.Width && Bounds("ResizeHandle").Bottom <= window.Height,
                        "Resize handle fits inside the window in ring view");
                    if (Visible("ClaudeBlock"))
                        names.AddRange(new[] { "PlanRow", "ClaudePlanRow", "ClaudePrimaryRing", "ClaudeSecondaryRing" });
                    Check(!Visible("PrimaryPanel") && !Visible("SecondaryPanel")
                        && (!Visible("ClaudeBlock") || (!Visible("ClaudePrimaryPanel") && !Visible("ClaudeSecondaryPanel"))),
                        "Visible rings replace the bar panels");
                    foreach (string ring in names.Where(name => name.EndsWith("Ring", StringComparison.Ordinal)))
                        Check(!Bounds(ring).IntersectsWith(Bounds("ResizeHandle")),
                            $"{ring} leaves the handle accessible ({Bounds(ring)} and {Bounds("ResizeHandle")})");
                }
                else
                {
                    names.AddRange(new[] { "PrimaryLabel", "PrimaryValue", "PrimaryBar", "SecondaryLabel", "SecondaryValue", "SecondaryBar" });
                    if (Visible("PrimaryReset")) names.AddRange(new[] { "PrimaryReset", "SecondaryReset" });
                    if (Visible("ClaudeBlock"))
                    {
                        names.AddRange(new[] { "ClaudePrimaryLabel", "ClaudePrimaryValue", "ClaudePrimaryBar", "ClaudeSecondaryLabel", "ClaudeSecondaryValue", "ClaudeSecondaryBar" });
                        if (Visible("ClaudePrimaryReset")) names.AddRange(new[] { "ClaudePrimaryReset", "ClaudeSecondaryReset" });
                        if (Visible("ClaudePlanRow")) names.Add("ClaudePlanRow");
                    }
                }
                if (((FrameworkElement)window.FindName("TaskLists")).Visibility == Visibility.Visible)
                    names.AddRange(new[] { "TaskLists", "FiveHourTasks", "WeeklyTasks" });
                if (((FrameworkElement)window.FindName("Footer")).Visibility == Visibility.Visible)
                {
                    names.Add("Footer"); names.Add("StatusText");
                    if (((FrameworkElement)window.FindName("SourceText")).Visibility == Visibility.Visible) names.Add("SourceText");
                }
                foreach (string name in names)
                {
                    Rect bounds = Bounds(name);
                    Check(bounds.Width > 0 && bounds.Height > 0 && bounds.Left >= content.Left && bounds.Top >= content.Top
                        && bounds.Right <= content.Right + 1
                        && bounds.Bottom <= Math.Min(content.Bottom + 1, visibleBottom),
                        name + " fits inside the card at " + window.Width + " × " + window.Height
                        + $" (bounds {bounds}, content {content}, visible bottom {visibleBottom})");
                    if (window.FindName(name) is System.Windows.Controls.TextBlock text)
                        Check(bounds.Height >= text.FontSize, name + " text is not vertically clipped (height " + bounds.Height + ")");
                }
                if (file is null) return;
                var bitmap = new RenderTargetBitmap((int)window.Width, (int)window.Height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(root);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                Directory.CreateDirectory(".build");
                using var output = File.Create(Path.Combine(".build", file));
                encoder.Save(output);
            }
            Render("window-codex-compact-rings.png");
            window.Width = 240; window.Height = 120;
            // Use long representative readings to expose narrow-layout overlap.
            ((System.Windows.Controls.TextBlock)window.FindName("PrimaryValue")).Text = "99.9%";
            ((System.Windows.Controls.TextBlock)window.FindName("SecondaryValue")).Text = "100%";
            ((System.Windows.Controls.TextBlock)window.FindName("PrimaryReset")).Text = "Resets in 4h 59m";
            ((System.Windows.Controls.TextBlock)window.FindName("SecondaryReset")).Text = "Resets in 6d 23h";
            Render("window-compact-narrow-bars.png");
            Check(Bounds("PrimaryValue").Top >= Bounds("PrimaryLabel").Bottom
                && Bounds("SecondaryValue").Top >= Bounds("SecondaryLabel").Bottom, "Narrow labels do not overlap percentages");
            Check(((FrameworkElement)window.FindName("AutoResumeToggle")).Visibility == Visibility.Collapsed
                && ((FrameworkElement)window.FindName("PinButton")).Visibility == Visibility.Collapsed,
                "Secondary header controls hide at narrow widths");
            Check(((FrameworkElement)window.FindName("Footer")).Visibility == Visibility.Collapsed, "Short compact windows hide the footer");
            window.Width = 432; window.Height = 162;
            Render("window-compact-default.png");
            Check(((FrameworkElement)window.FindName("AutoResumeToggle")).Visibility == Visibility.Visible
                && ((FrameworkElement)window.FindName("Footer")).Visibility == Visibility.Visible,
                "Growing the compact window restores header controls and status");
            window.Width = 240; window.Height = 160;
            Render("window-compact-narrow-footer.png");
            window.Width = 432; window.Height = 120;
            Render("window-compact-wide-short.png");
            Call("SetCompact", false, false);
            grip.RaiseEvent(new DragDeltaEventArgs(-10000, -10000) { RoutedEvent = Thumb.DragDeltaEvent });
            Check(window.Width == 128 && window.Height == 60, "Full view reaches the same ring minimum");
            Render("window-codex-full-rings.png");
            string claudeFolder = Path.Combine(Path.GetTempPath(), "ClaudeWindowChecks-" + Guid.NewGuid());
            string? previousFolder = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
            var previousContext = System.Threading.SynchronizationContext.Current;
            try
            {
                Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", claudeFolder);
                System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(window.Dispatcher));
                settings.Provider = "Claude";
                Call("SetCompact", true, false);
                window.Width = 240; window.Height = 120;
                Call("UpdateProvider");
                Check(window.Title == "Claude Usage" && ((System.Windows.Controls.TextBlock)window.FindName("ProviderText")).Text == "Claude",
                    "Claude selection updates the window title and visible provider");
                string claudeInput = System.Text.Json.JsonSerializer.Serialize(new
                {
                    prompt_cache = new { expires_at = DateTimeOffset.UtcNow.AddSeconds(100).ToUnixTimeSeconds(), recache_tokens_if_cold = 183402 },
                    rate_limits = new
                    {
                        five_hour = new { used_percentage = 23.5, resets_at = DateTimeOffset.UtcNow.AddHours(4).ToUnixTimeSeconds() },
                        seven_day = new { used_percentage = 41.2, resets_at = DateTimeOffset.UtcNow.AddDays(5).ToUnixTimeSeconds() }
                    }
                });
                ClaudeUsage.Capture(claudeInput, claudeFolder, DateTimeOffset.UtcNow);
                void Refresh()
                {
                    var task = (Task)typeof(MainWindow).GetMethod("RefreshAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, null)!;
                    var frame = new DispatcherFrame();
                    _ = task.ContinueWith(_ => window.Dispatcher.BeginInvoke(new Action(() => frame.Continue = false)), TaskScheduler.Default);
                    Dispatcher.PushFrame(frame);
                    task.GetAwaiter().GetResult();
                }
                Refresh();
                Check(((System.Windows.Controls.ProgressBar)window.FindName("PrimaryBar")).Value == 76.5
                    && ((System.Windows.Controls.ProgressBar)window.FindName("SecondaryBar")).Value == 58.8,
                    "Claude refresh displays both allowances from the status-line snapshot");
                var taskbar = window.TaskbarItemInfo;
                string TrayText() => (string)Field("tray").GetType().GetProperty("Text")!.GetValue(Field("tray"))!;
                Check(taskbar.ProgressState == TaskbarItemProgressState.Normal && Math.Abs(taskbar.ProgressValue - 0.588) < 1e-9
                    && taskbar.Overlay is BitmapSource && typeof(MainWindow).GetField("badge", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window) is not null,
                    "Taskbar button shows the tighter Claude window as progress with a number badge");
                Check(TrayText().StartsWith("Claude: 5-hour", StringComparison.Ordinal) && TrayText().Contains("Weekly"),
                    "Tray tooltip lists both Claude windows");
                Check(((System.Windows.Controls.TextBlock)window.FindName("StatusText")).Text.Contains("Claude Code snapshot"),
                    "Claude readings identify themselves as snapshots");
                Check(((System.Windows.Controls.TextBlock)window.FindName("PrimaryReset")).Text.Contains("empty ~")
                    && ((System.Windows.Controls.TextBlock)window.FindName("PrimaryReset")).ToolTip.ToString()!.Contains("average pace"),
                    "Claude window shows its pace forecast and explanation");
                Check(((System.Windows.Controls.TextBlock)window.FindName("SourceText")).Text.Contains("re-cache ~183k tokens")
                    && ((System.Windows.Controls.Border)window.FindName("Card")).ToolTip.ToString()!.Contains("most recently updated"),
                    "Claude cache countdown appears in the footer and compact tooltip");
                Check(((FrameworkElement)window.FindName("AutoResumeToggle")).Visibility == Visibility.Collapsed,
                    "Claude display hides the unsupported automatic recovery control");
                Render("window-claude-minimum.png");
                grip.RaiseEvent(new DragDeltaEventArgs(-10000, -10000) { RoutedEvent = Thumb.DragDeltaEvent });
                Render("window-claude-rings.png");
                Check(window.Width == 128 && window.Height == 60
                    && ((FrameworkElement)window.FindName("PrimaryRing")).ToolTip.ToString()!.Contains("Claude", StringComparison.Ordinal),
                    "Single-provider ring view handles Claude readings");
                Call("SetCompact", false, false);
                Render("window-claude-full.png");
                ClaudeUsage.ConfigureStatusLine(claudeFolder, "old-widget.exe");
                Refresh();
                Check(((System.Windows.Controls.TextBlock)window.FindName("SourceText")).Text.Contains("needs setup"),
                    "A moved widget's setup warning remains visible when cache data exists");
                File.Delete(Path.Combine(claudeFolder, "usage-widget", "usage.json"));
                Refresh();
                Check(((System.Windows.Controls.ProgressBar)window.FindName("PrimaryBar")).Value == 0
                    && ((System.Windows.Controls.TextBlock)window.FindName("PrimaryValue")).Text == "—"
                    && ((System.Windows.Controls.TextBlock)window.FindName("PrimaryReset")).ToolTip is null,
                    "Missing Claude data clears the old balance instead of falling back to Codex");
                Check(window.TaskbarItemInfo.ProgressState == TaskbarItemProgressState.None && window.TaskbarItemInfo.Overlay is null
                    && typeof(MainWindow).GetField("badge", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window) is null,
                    "Missing Claude data clears the taskbar progress and tray number");
                settings.Provider = "Codex";
                Call("UpdateProvider");
                Check(window.Title == "Codex Usage" && ((System.Windows.Controls.TextBlock)window.FindName("PrimaryValue")).Text == "—",
                    "Switching back to Codex clears the Claude balance immediately");

                // Both tools. A fake Codex reader keeps the checks from starting Codex; an empty folder stands in for local sessions.
                settings.CodexFolder = Path.Combine(claudeFolder, "codex-home");
                LiveUsage FakeCodex(double primaryUsed = 10, double secondaryUsed = 20) => new(new UsageSnapshot(DateTimeOffset.UtcNow, "plus",
                    new UsageWindow(primaryUsed, 300, DateTimeOffset.UtcNow.AddHours(3)), new UsageWindow(secondaryUsed, 10080, DateTimeOffset.UtcNow.AddDays(4))), null, true);
                SetField("readLive", new Func<string, CancellationToken, Task<LiveUsage>>((_, _) => Task.FromResult(FakeCodex())));
                ClaudeUsage.Capture(claudeInput, claudeFolder, DateTimeOffset.UtcNow);
                T Find<T>(string name) => (T)window.FindName(name);
                Color BrushColor(string name) => ((SolidColorBrush)(window.FindName(name) is System.Windows.Controls.ProgressBar bar ? bar.Foreground : Find<System.Windows.Controls.TextBlock>(name).Foreground)).Color;
                settings.Provider = "Both";
                settings.BothFullWidth = 440; settings.BothFullHeight = 400; settings.BothCompactWidth = 432; settings.BothCompactHeight = 180;
                Call("SetCompact", false, false);
                Call("UpdateProvider");
                Check(window.Title == "Token Usage" && Find<System.Windows.Controls.TextBlock>("ProviderText").Text == "Codex + Claude"
                    && Find<FrameworkElement>("ClaudeBlock").Visibility == Visibility.Visible,
                    "Both mode shows Codex and Claude Code together");
                Refresh();
                Check(Find<System.Windows.Controls.ProgressBar>("PrimaryBar").Value == 90 && Find<System.Windows.Controls.ProgressBar>("SecondaryBar").Value == 80
                    && Find<System.Windows.Controls.ProgressBar>("ClaudePrimaryBar").Value == 76.5 && Find<System.Windows.Controls.ProgressBar>("ClaudeSecondaryBar").Value == 58.8,
                    "Both mode fills all four windows");
                Check(BrushColor("PrimaryBar") != BrushColor("ClaudePrimaryBar") && BrushColor("PrimaryValue") == BrushColor("ClaudePrimaryValue"),
                    "Codex and Claude bars differ while their percentage text shares the warning colour");
                string IconText(string field) => (string)Field(field).GetType().GetProperty("Text")!.GetValue(Field(field))!;
                Check(Field("claudeTray") is not null && Field("claudeBadge") is not null
                    && IconText("tray").StartsWith("Codex:", StringComparison.Ordinal) && IconText("claudeTray").StartsWith("Claude:", StringComparison.Ordinal),
                    "Both mode shows one tray number per tool");
                Check(Math.Abs(window.TaskbarItemInfo.ProgressValue - 0.588) < 1e-9 && window.TaskbarItemInfo.Overlay is BitmapSource,
                    "The taskbar follows the tool with less room left");
                Render("window-both-full-default.png");
                Check(Bounds("UsageGrid").Right <= Bounds("ClaudeBlock").Left,
                    "Wide Full view puts Codex left of Claude");
                window.Width = 210; window.Height = 220;
                Render("window-both-full-stacked.png");
                Check(Find<FrameworkElement>("PrimaryRing").Visibility == Visibility.Collapsed
                    && Bounds("UsageGrid").Bottom <= Bounds("ClaudeBlock").Top, "Narrow tall Full view keeps stacked bars");
                grip.RaiseEvent(new DragDeltaEventArgs(-10000, -10000) { RoutedEvent = Thumb.DragDeltaEvent });
                Check(window.Width == 128 && window.Height == 92, "Full Both view reaches the ring minimum");
                Render("window-both-full-rings.png");
                window.Width = 440; window.Height = 400;
                Render("window-both-full-restored.png");
                Check(Find<FrameworkElement>("PrimaryRing").Visibility == Visibility.Collapsed
                    && Find<ProgressBar>("PrimaryBar").Value == 90 && Find<ProgressBar>("ClaudePrimaryBar").Value == 76.5,
                    "Growing Full view restores bars with the same readings");
                Call("SetCompact", true, false);
                Check(window.Width == 432 && window.Height == 180, "Compact Both mode restores its own size");
                Render("window-both-compact-default.png");
                Check(Bounds("UsageGrid").Right <= Bounds("ClaudeBlock").Left,
                    "Wide Compact view puts Codex left of Claude");
                Check(Find<FrameworkElement>("PlanRow").Visibility == Visibility.Visible
                    && Find<FrameworkElement>("ClaudePlanRow").Visibility == Visibility.Visible,
                    "Compact Both shows a heading for each provider");
                Check(Find<FrameworkElement>("Footer").Visibility == Visibility.Visible, "Compact Both mode shows the footer at its default size");
                grip.RaiseEvent(new DragDeltaEventArgs(-112, 0) { RoutedEvent = Thumb.DragDeltaEvent });
                Render("window-both-compact-stacked.png");
                Check(window.Width == 320 && window.Height == 180 && Bounds("UsageGrid").Bottom <= Bounds("ClaudeBlock").Top,
                    "Reducing only width stacks Codex above Claude");
                window.Width = 300; window.Height = 160;
                Render("window-both-compact-old-minimum.png");
                Check(Bounds("UsageGrid").Bottom <= Bounds("ClaudeBlock").Top, "Existing compact minimum fits stacked providers");
                window.Width = 430;
                grip.RaiseEvent(new DragDeltaEventArgs(0, -10000) { RoutedEvent = Thumb.DragDeltaEvent });
                Check(window.Width == 430 && window.Height == 92, "Shrinking height alone leaves width unchanged");
                Render("window-both-wide-short-rings.png");
                Check(Bounds("UsageGrid").Right <= Bounds("ClaudeBlock").Left, "Wide short view groups rings in two columns");
                grip.RaiseEvent(new DragDeltaEventArgs(-10000, 0) { RoutedEvent = Thumb.DragDeltaEvent });
                Check(window.Width == 128 && window.Height == 92, "Compact Both reaches the same ring minimum");
                SetField("readLive", new Func<string, CancellationToken, Task<LiveUsage>>((_, _) => Task.FromResult(FakeCodex(0, 100))));
                Refresh();
                Render("window-both-compact-rings.png");
                var fullRing = Find<FrameworkElement>("PrimaryRing");
                var emptyRing = Find<FrameworkElement>("SecondaryRing");
                var claudeRing = Find<FrameworkElement>("ClaudePrimaryRing");
                int Ellipses(FrameworkElement ring) => VisualTreeHelper.GetDrawing(ring).Children
                    .OfType<GeometryDrawing>().Count(drawing => drawing.Geometry is EllipseGeometry);
                Check(Ellipses(fullRing) == 2 && Ellipses(emptyRing) == 1
                    && fullRing.ToolTip.ToString()!.Contains("100% remaining") && emptyRing.ToolTip.ToString()!.Contains("0% remaining"),
                    "100% draws a full ring and 0% draws only the track");
                Check(claudeRing.ToolTip.ToString()!.Contains("Claude · 5-hour window")
                    && claudeRing.ToolTip.ToString()!.Contains(76.5.ToString("0.#") + "% remaining")
                    && claudeRing.ToolTip.ToString()!.Contains("Resets in"),
                    "Ring details identify the tool and window and show the exact reading and reset");
                var peer = UIElementAutomationPeer.CreatePeerForElement(claudeRing);
                Check(claudeRing.Focusable && KeyboardNavigation.GetIsTabStop(claudeRing)
                    && ToolTipService.GetShowsToolTipOnKeyboardFocus(claudeRing) == true
                    && peer is not null && peer.GetName().Contains("Claude · 5-hour window") && peer.GetHelpText().Contains("Resets in"),
                    "Ring details are available to keyboard and screen-reader users");
                using (var input = new HwndSource(new HwndSourceParameters("Widget resize check") { Width = 1, Height = 1 }))
                {
                    var right = new KeyEventArgs(Keyboard.PrimaryDevice, input, 0, Key.Right) { RoutedEvent = Keyboard.KeyDownEvent };
                    grip.RaiseEvent(right);
                    Check(grip.Focusable && grip.IsTabStop && right.Handled && window.Width == 138 && window.Height == 92,
                        "The resize handle can grow the window with the arrow keys");
                }
                var cells = (Array)Field("mainCells");
                var now = DateTimeOffset.UtcNow;
                Call("ShowWindow", new UsageWindow(0.04, 300, now.AddHours(1)), cells.GetValue(0)!, "Codex", now, now, false);
                string preciseReading = 99.96.ToString() + "% remaining";
                Check(fullRing.ToolTip.ToString()!.Contains(preciseReading)
                    && UIElementAutomationPeer.CreatePeerForElement(fullRing)!.GetHelpText().Contains(preciseReading),
                    "Ring details preserve precision when a reading is just below 100%");
                Call("ShowWindow", new UsageWindow(20, 300, now.AddHours(1)), cells.GetValue(0)!, "Codex", now, now.AddMinutes(-20), true);
                Call("ShowWindow", new UsageWindow(20, 10080, now.AddMinutes(-1)), cells.GetValue(1)!, "Codex", now, now, false);
                Render("window-both-unavailable-rings.png");
                Check(Ellipses(fullRing) == 1 && fullRing.ToolTip.ToString()!.Contains("stale", StringComparison.OrdinalIgnoreCase)
                    && Ellipses(emptyRing) == 1 && emptyRing.ToolTip.ToString()!.Contains("Reset passed"),
                    "Stale and expired windows use empty rings with an explanation");
                SetField("readLive", new Func<string, CancellationToken, Task<LiveUsage>>((_, _) => Task.FromResult(FakeCodex())));
                Refresh();
                window.Width = 432; window.Height = 180;
                Render("window-both-compact-restored.png");
                Check(Find<FrameworkElement>("PrimaryRing").Visibility == Visibility.Collapsed
                    && Find<ProgressBar>("PrimaryBar").Value == 90 && Find<ProgressBar>("ClaudePrimaryBar").Value == 76.5,
                    "Growing Compact view restores bars with the same readings");
                foreach (bool compact in new[] { false, true })
                {
                    Call("SetCompact", compact, false);
                    foreach (var (width, height) in new[] { (190, 150), (190, 170), (190, 200), (230, 150),
                        (245, 280), (245, 320), (359, 150), (360, 120), (360, 180), (360, 225), (360, 270) })
                    {
                        window.Width = width; window.Height = height;
                        Render(null);
                    }
                }
                SetField("lastLive", null);
                SetField("readLive", new Func<string, CancellationToken, Task<LiveUsage>>((_, _) => Task.FromException<LiveUsage>(new IOException("offline"))));
                Refresh();
                Check(Find<System.Windows.Controls.TextBlock>("PrimaryValue").Text == "—" && Find<System.Windows.Controls.ProgressBar>("ClaudePrimaryBar").Value == 76.5,
                    "A failed Codex read leaves the Claude numbers in place");
                SetField("readLive", new Func<string, CancellationToken, Task<LiveUsage>>((_, _) => Task.FromResult(FakeCodex())));
                File.Delete(Path.Combine(claudeFolder, "usage-widget", "usage.json"));
                Refresh();
                Check(Find<System.Windows.Controls.TextBlock>("ClaudePrimaryValue").Text == "—" && Find<System.Windows.Controls.ProgressBar>("PrimaryBar").Value == 90,
                    "Missing Claude data leaves the Codex numbers in place");
                window.Width = 128; window.Height = 92;
                Render("window-both-missing-rings.png");
                Check(Ellipses(claudeRing) == 1 && claudeRing.ToolTip.ToString()!.Contains("No window reported"),
                    "Missing Claude data uses an empty ring with an explanation");
                settings.Provider = "Codex";
                Call("UpdateProvider");
                Check(Field("claudeTray") is null && Find<FrameworkElement>("ClaudeBlock").Visibility == Visibility.Collapsed,
                    "Leaving Both mode removes the Claude tray icon and section");
            }
            finally
            {
                Environment.SetEnvironmentVariable("CLAUDE_CONFIG_DIR", previousFolder);
                System.Threading.SynchronizationContext.SetSynchronizationContext(previousContext);
                if (Directory.Exists(claudeFolder)) Directory.Delete(claudeFolder, recursive: true);
            }
            var badgeType = typeof(MainWindow).Assembly.GetType("TokenUsageTracker.TrayBadge")!;
            foreach (var (text, provider) in new[] { ("0", "Codex"), ("58", "Claude"), ("100", "Codex") })
            {
                var rendered = (IDisposable)badgeType.GetMethod("Render")!.Invoke(null, new object[] { text, UsageLevel.Critical, 16, provider, true })!;
                var image = (BitmapSource)badgeType.GetProperty("Image")!.GetValue(rendered)!;
                Check(image.PixelWidth == 16 && image.PixelHeight == 16, $"Tray badge \"{text}\" renders at the small icon size");
                if (text == "100")
                {
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(image));
                    using var output = File.Create(Path.Combine(".build", "tray-badge-100.png"));
                    encoder.Save(output);
                }
                rendered.Dispose();
            }
            Check(!window.IsLoaded, "Window checks never start account polling or task recovery");
            Console.WriteLine($"All {checks} window checks passed.");
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            Environment.ExitCode = 1;
        }
        finally
        {
            ((IDisposable)Field("tray")).Dispose();
            (typeof(MainWindow).GetField("claudeTray", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window) as IDisposable)?.Dispose();
            ((IDisposable)Field("resume")).Dispose();
            if (File.Exists(noticeState)) File.Delete(noticeState);
        }
    }
}
