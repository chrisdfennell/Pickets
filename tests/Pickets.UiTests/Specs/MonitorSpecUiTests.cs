using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Pickets.Services;
using Xunit;

namespace Pickets.UiTests.Specs
{
    /// <summary>docs/specs/monitor.md, on real system monitor windows.</summary>
    public class MonitorSpecUiTests
    {
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
        private struct POINT { public int X, Y; }

        // Somewhere the mouse isn't, so a rolled-up monitor doesn't peek open under it.
        private static (double Left, double Top) AwayFromMouse()
        {
            GetCursorPos(out var p);
            return (p.X < 900 ? 1000 : 100, p.Y < 500 ? 560 : 80);
        }

        private static FenceModel Monitor(string name, params MonitorTileConfig[] tiles)
        {
            var (left, top) = AwayFromMouse();
            return new FenceModel { Name = name, IsMonitor = true, Tiles = tiles.ToList(), Left = left, Top = top, Width = 360, Height = 420 };
        }

        private static MonitorTileConfig T(string kind, string? drive = null, bool graph = true) => new() { Kind = kind, Drive = drive, Graph = graph };

        private static FenceWindow Open(FenceModel model)
        {
            var w = new FenceWindow(model);
            w.Show();
            Ui.Pump(500);
            return w;
        }

        private static HashSet<string>? Viewing(FenceWindow w) =>
            SystemMonitor.Viewers.TryGetValue(w, out var kinds) ? kinds : null;

        private static string FirstDrive() => SystemMonitor.FixedDrives().First().Name;

        [Fact]
        public void Tile_size_follows_the_fence_s_size_setting()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                foreach (var (size, width, value, graph) in new[]
                         { (FenceIconSize.Small, 124, 17, 22), (FenceIconSize.Medium, 156, 22, 30), (FenceIconSize.Large, 196, 28, 40) })
                {
                    var m = Monitor("Sizes", T("cpu"));
                    m.IconSize = size;
                    var w = new FenceWindow(m);
                    // MON-128 tile width, value text and graph height for each tile size
                    Assert.Equal((width, value, graph), ((int)w.MonitorTileWidth, (int)w.MonitorValueSize, (int)w.MonitorGraphHeight));
                    w.Close();
                }
            });
        }

        [Fact]
        public void A_monitor_reads_what_its_tiles_show_only_while_it_can_be_seen()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var w = Open(Monitor("Reads", T("cpu"), T("memory", graph: false), T("clock"), T("network"), T("netinfo")));
                Assert.True(Viewing(w)!.SetEquals(new[] { "cpu", "memory", "clock", "network", "netinfo" }),
                            "MON-153 open, a monitor reads every kind of tile it has");

                w.ToggleCollapsed();
                Ui.Pump(700);
                Assert.True(w.IsCollapsed);
                Assert.True(Viewing(w)!.SetEquals(new[] { "cpu", "network" }),
                            "MON-153 rolled up, only the kinds whose line graph is on: " + string.Join(",", Viewing(w)!));

                w.Hide();
                Ui.Pump(200);
                Assert.Null(Viewing(w)); // MON-153 hidden, it reads nothing
                w.Show();
                Ui.Pump(300);
                Assert.True(Viewing(w)!.SetEquals(new[] { "cpu", "network" }), "MON-153 shown again, rolled up");

                var quiet = Open(Monitor("Quiet", T("clock"), T("netinfo")));
                quiet.ToggleCollapsed();
                Ui.Pump(700);
                Assert.Null(Viewing(quiet)); // MON-153 rolled up with no graphs, it reads nothing

                w.Close();
                Ui.Pump(200);
                Assert.Null(Viewing(w)); // MON-153 closed, it reads nothing
            });
        }

        [Fact]
        public void Rolled_up_a_reading_changes_only_the_graph_tiles()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var w = Open(Monitor("Rolled", T("cpu"), T("netinfo")));
                var cpu = w.MonitorTiles[0];
                var info = w.MonitorTiles[1];
                w.OnSampled(new SystemSnapshot { CpuPercent = 10, NetAddress = "192.168.1.5", NetName = "Wi-Fi" });
                Assert.Equal("192.168.1.5", info.Value); // MON-154 open, every tile takes the reading

                w.ToggleCollapsed();
                Ui.Pump(700);
                Assert.True(w.IsCollapsed);
                string before = info.Value;
                w.OnSampled(new SystemSnapshot { CpuPercent = 50 });
                Assert.Equal("50%", cpu.Value); // MON-154 the graph tile takes the reading
                Assert.Equal(before, info.Value); // MON-154 the others keep their last values (not "Offline")
            });
        }

        [Fact]
        public void A_skipped_reading_leaves_a_gap_in_line_graphs_only()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var drive = FirstDrive();
                var w = Open(Monitor("Gaps", T("cpu"), T("network"), T("disk", drive), T("clock")));
                var snap = new SystemSnapshot
                {
                    CpuPercent = 20,
                    NetDownBytesPerSec = 1e6,
                    Drives = new[] { new DriveSample(drive, "", 100, 40) }
                };
                w.OnSampled(snap);
                var cpu = w.MonitorTiles.Single(t => t.Metric == "cpu");
                var net = w.MonitorTiles.Single(t => t.Metric == "network");
                var disk = w.MonitorTiles.Single(t => t.Metric == "disk");
                int count = cpu.Graph.Count;

                w.OnSkipped();
                Assert.True(double.IsNaN(cpu.Graph[^1]) && double.IsNaN(net.Graph[^1]), "MON-094 line graphs get a gap");
                Assert.Equal(count + 1, cpu.Graph.Count); // MON-094 one gap per skipped reading
                Assert.Equal(0.6, disk.Fraction, 6); // MON-094 bars don't
                Assert.Empty(disk.Graph); // MON-094

                w.Hide();
                Ui.Pump(200);
                w.OnSkipped();
                Assert.Equal(count + 1, cpu.Graph.Count); // MON-094 a monitor that isn't on screen gets no gap
            });
        }

        [Fact]
        public void A_monitor_s_fence_menu_is_about_tiles_not_files()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var w = Open(Monitor("Menu", T("cpu")));
                var fence = Open(new FenceModel { Name = "Plain", Left = 200, Top = 200, Width = 300, Height = 200 });
                w.RefreshMenuChecks();
                fence.RefreshMenuChecks();

                Assert.Equal("Tile size", w.IconSizeMenu.Header); // MON-122
                Assert.Equal("Icon size", fence.IconSizeMenu.Header); // MON-122 only monitors say Tile size
                Assert.True(w.MiMonitorAdd.Visibility == Visibility.Visible && w.MiMonitorEdit.Visibility == Visibility.Visible,
                            "MON-122 Add tile and Edit tiles… on a monitor");
                Assert.True(fence.MiMonitorAdd.Visibility == Visibility.Collapsed, "MON-122 and not on a fence");
                Assert.Equal("Add tile", w.MiMonitorAdd.Header); // MON-122
                Assert.Equal(MonitorMetrics.All.Length, w.MiMonitorAdd.Items.Count); // MON-122 MON-123 filled with every kind
                foreach (var hidden in new[] { w.MiOpenFolder, w.SortMenu, w.MiSystemShortcuts, w.MiOpenAll, w.MiCloseAll, w.MiAddTab })
                    Assert.True(hidden.Visibility == Visibility.Collapsed, "MON-122 no " + hidden.Header + " on a monitor");
            });
        }

        private static List<MenuItem> TileMenu(FenceWindow w, MonitorTile tile)
        {
            w.ShowTileMenu(tile, w);
            var menu = w._dropMenu!;
            Ui.Pump(150);
            var items = menu.Items.OfType<MenuItem>().ToList();
            menu.IsOpen = false;
            Ui.Pump(150);
            return items;
        }

        [Fact]
        public void A_tile_s_menu()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var drive = FirstDrive();
                var w = Open(Monitor("Tiles", T("cpu"), T("disk", drive), T("netinfo"), T("clock")));
                int changed = 0;
                w.Changed += (_, __) => changed++;
                var tiles = w.MonitorTiles.ToList();

                var cpu = TileMenu(w, tiles[0]);
                // MON-125 the items, in order
                Assert.Equal(new[] { "Open details", "Rename tile…", "Show graph", "Move earlier", "Move later", "Add tile", "Edit tiles…", "Remove tile" },
                             cpu.Select(m => (string)m.Header));
                Assert.True(cpu[2].IsCheckable && cpu[2].IsChecked, "MON-125 Show graph is checked while the graph shows");
                Assert.False(cpu[3].IsEnabled, "MON-126 Move earlier is grayed out on the first tile");
                Assert.True(cpu[4].IsEnabled, "MON-126 Move later works there");
                Assert.Equal("Delete", cpu[7].InputGestureText); // MON-125 Remove tile (Delete)

                Assert.Equal("Show bar", (string)TileMenu(w, tiles[1])[2].Header); // MON-125 Show bar for disk space

                bool? asked = null;
                FenceWindow.RequestPublicIp = on => asked = on;
                try
                {
                    var info = TileMenu(w, tiles[2]);
                    // MON-125 no graph for Network info, but Show public IP
                    Assert.Equal(new[] { "Open details", "Rename tile…", "Show public IP", "Move earlier", "Move later", "Add tile", "Edit tiles…", "Remove tile" },
                                 info.Select(m => (string)m.Header));
                    Assert.Equal("Asks Cloudflare's icanhazip.com for the address the internet sees (it sees your address too)", info[2].ToolTip); // MON-161
                    Assert.False(info[2].IsChecked, "MON-161 checked as the setting is");
                    info[2].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.Equal(true, asked); // MON-161 switches the one setting
                }
                finally { FenceWindow.RequestPublicIp = null; }

                var clock = TileMenu(w, tiles[3]);
                Assert.DoesNotContain(clock, m => ((string)m.Header).StartsWith("Show")); // MON-125 nothing to show or hide for the clock
                Assert.False(clock.Single(m => (string)m.Header == "Move later").IsEnabled, "MON-126 Move later is grayed out on the last tile");

                cpu = TileMenu(w, tiles[0]);
                cpu[2].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Assert.False(tiles[0].Config.Graph, "MON-126 Show graph turns the graph off");
                Assert.False(tiles[0].ShowsGraph, "MON-126 and the tile hides it");
                Assert.Equal(1, changed); // MON-126 and saves
            });
        }

        [Fact]
        public void Adding_moving_and_removing_tiles()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var w = Open(Monitor("Edit", T("cpu"), T("network")));
                int changed = 0;
                w.Changed += (_, __) => changed++;
                var cpu = w.MonitorTiles[0];
                w.OnSampled(new SystemSnapshot { CpuPercent = 30, NetDownBytesPerSec = 5 });
                int history = cpu.Graph.Count;

                w.AddTile(new MonitorTileConfig { Kind = "clock" });
                Assert.Equal(new[] { "CPU", "Network", "Clock" }, w.MonitorTiles.Select(t => t.Label)); // MON-124 at the end
                Assert.Equal("clock", w.MonitorConfig.Last().Kind); // MON-124
                Assert.Equal("Added Clock", w.Announcer.Text); // MON-124 announced
                Assert.Equal(1, changed); // MON-124 saved

                w.MoveTile(cpu, -1);
                Assert.Equal(1, changed); // MON-126 nothing before the first tile
                w.MoveTile(cpu, +1);
                Assert.Equal(new[] { "Network", "CPU", "Clock" }, w.MonitorTiles.Select(t => t.Label)); // MON-126 swapped with its neighbor
                Assert.Equal(new[] { "network", "cpu", "clock" }, w.MonitorConfig.Select(t => t.Kind)); // MON-126
                Assert.Equal(2, changed); // MON-126 saved
                Assert.Same(cpu, w.MonitorTiles[1]); // MON-121 the same tile, graph and all
                Assert.True(cpu.Graph.Count >= history, "MON-121 its history kept"); // later readings may have come in

                w.RemoveTile(w.MonitorTiles[0]);
                Assert.Equal(new[] { "CPU", "Clock" }, w.MonitorTiles.Select(t => t.Label)); // MON-126 removed
                Assert.Equal("Removed Network", w.Announcer.Text); // MON-126 announced
                Assert.Equal(3, changed); // MON-126 saved
                Assert.Same(cpu, w.MonitorTiles[0]); // MON-121
            });
        }

        [Fact]
        public void A_monitor_shows_its_tiles_in_order_and_leaves_off_what_it_cant_show()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                // Wait for the background check, so it can't overwrite what this test sets.
                SystemMonitor.IsAvailable(MonitorMetrics.DiskIo);
                Assert.True(Ui.WaitUntil(() => { lock (SystemMonitor.Available) return SystemMonitor.Available.ContainsKey(MonitorMetrics.DiskIo); }, 30000));
                bool original;
                lock (SystemMonitor.Available) original = SystemMonitor.Available[MonitorMetrics.DiskIo];
                try
                {
                    lock (SystemMonitor.Available) SystemMonitor.Available[MonitorMetrics.DiskIo] = true;
                    var w = Open(Monitor("Order", T("network"), T("disk", "Q:"), T("diskio"), T("cpu")));
                    w.OnSampled(new SystemSnapshot { Drives = new[] { new DriveSample("C:", "", 10, 5) } });
                    // MON-120 in the order of the list, without a drive the reading doesn't have
                    Assert.Equal(new[] { "Network", "Disk activity", "CPU" }, w.MonitorTiles.Select(t => t.Label));

                    lock (SystemMonitor.Available) SystemMonitor.Available[MonitorMetrics.DiskIo] = false;
                    w.OnAvailabilityChanged();
                    Assert.Equal(new[] { "Network", "CPU" }, w.MonitorTiles.Select(t => t.Label)); // MON-120 MON-140 dropped once it isn't available
                    Assert.Equal(4, w.MonitorConfig.Count); // MON-140 but kept in the monitor's list
                }
                finally { lock (SystemMonitor.Available) SystemMonitor.Available[MonitorMetrics.DiskIo] = original; }
            });
        }

        [Fact]
        public void A_monitor_holds_no_items_and_stays_out_of_searches()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var w = Open(Monitor("Items", T("cpu"), T("disk", "C:"), T("netinfo")));
                // MON-032 the Pickets window's description of it
                Assert.Equal("CPU, Disk C:, Network info", w.MonitorSummary);

                Assert.False(w.AllowDrop, "MON-180 nothing can be dropped on a monitor");
                w.AddItems(new[] { @"C:\Users\me\Desktop\a.txt" });
                Assert.Empty(w.Model.ItemPaths); // MON-180 items added to it are ignored

                Assert.Equal(0, w.ApplySearch("cpu")); // MON-182 no matches, even for a tile's name
                Assert.Equal(0.25, w.MonitorItems.Opacity); // MON-182 its tiles fade
                w.ApplySearch(null);
                Assert.Equal(1, w.MonitorItems.Opacity); // MON-182 and come back

                w.ToggleCollapsed();
                Ui.Pump(700);
                Assert.Equal(Visibility.Collapsed, w.CountBadge.Visibility); // MON-183 no item count rolled up

                var empty = Open(Monitor("Empty"));
                Ui.Pump(300);
                Assert.Equal("no tiles", empty.MonitorSummary); // MON-032
                // MON-184 opened without tiles: the hint shows, naming the real menu entry
                Assert.Equal("Pick what to show: fence menu → Add tile", empty.EmptyHint.Text);
                Assert.Equal(Visibility.Visible, empty.EmptyHint.Visibility); // MON-184 opened without tiles
                Assert.Equal("Add tile", empty.MiMonitorAdd.Header); // MON-184 the entry the hint names exists
                empty.AddTile(new MonitorTileConfig { Kind = "clock" });
                Assert.Equal(Visibility.Collapsed, empty.EmptyHint.Visibility); // MON-184 a tile added: the hint goes
                empty.RemoveTile(empty.MonitorTiles[0]);
                Assert.Equal("Pick what to show: fence menu → Add tile", empty.EmptyHint.Text); // MON-184 its last tile removed
                Assert.Equal(Visibility.Visible, empty.EmptyHint.Visibility); // MON-184
                empty.ToggleCollapsed();
                Ui.Pump(700);
                Assert.Equal(Visibility.Collapsed, empty.EmptyHint.Visibility); // MON-184 only while it is open
            });
        }

        [Fact]
        public void A_monitor_from_1_13_gets_its_tiles_and_is_saved()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Monitor("Old");
                model.Tiles = null;
                model.Metrics = new() { "network", "cpu" };
                var w = new FenceWindow(model);
                int changed = 0;
                w.Changed += (_, __) => changed++;
                w.Show();
                Ui.Pump(300);
                Assert.Equal(new[] { "cpu", "network" }, model.Tiles!.Select(t => t.Kind)); // MON-020 tiles when it opens
                Assert.Null(model.Metrics); // MON-020 Metrics cleared
                Assert.Equal(1, changed); // MON-020 and the monitor saved
            });
        }

        [Fact]
        public void Graph_length_and_interval_from_settings_apply_to_open_monitors()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions { MonitorHistoryMinutes = 1, MonitorIntervalSeconds = 1 };
                var w = Open(Monitor("Length", T("cpu")));
                Assert.Equal(60, w.MonitorTiles[0].Capacity); // MON-090 1 minute at 1 second
                FenceWindow.Options.MonitorHistoryMinutes = 10;
                FenceWindow.Options.MonitorIntervalSeconds = 2;
                w.ApplyMonitorOptions();
                Assert.Equal(300, w.MonitorTiles[0].Capacity); // MON-090 MON-170 applied at once: 10 minutes at 2 seconds
            });
        }

        [Fact]
        public void List_view_shows_one_row_per_tile()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var m = Monitor("List", T("cpu"));
                m.View = FenceView.List;
                var w = Open(m);
                Assert.Same(w.FindResource("MonitorRowTemplate"), w.MonitorItems.ItemTemplate); // MON-129 a row per tile
                Assert.Same(w.FindResource("MonitorRowPanel"), w.MonitorItems.ItemsPanel); // MON-129 rows one under another
            });
        }

        private static System.Windows.Media.Color Brush(FenceWindow w, string key) => ((SolidColorBrush)w.Resources[key]).Color;

        [Fact]
        public void Graph_and_warning_colors()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var plain = Open(Monitor("Blue", T("cpu")));
                Assert.Equal(System.Windows.Media.Color.FromRgb(0x3B, 0x82, 0xF6), Brush(plain, "Fence.Graph")); // MON-095 blue without a color
                var red = Monitor("Red", T("cpu"));
                red.AccentColor = "#FF0000";
                Assert.Equal(Colors.Red, Brush(Open(red), "Fence.Graph")); // MON-095 the monitor's color

                // MON-105 a dark body: amber #FBBF24, red #F87171
                Assert.Equal((System.Windows.Media.Color.FromRgb(0xFB, 0xBF, 0x24), System.Windows.Media.Color.FromRgb(0xF8, 0x71, 0x71)),
                             (Brush(plain, "Fence.Warn"), Brush(plain, "Fence.Critical")));

                var isLight = typeof(Theme).GetProperty(nameof(Theme.IsLight))!;
                bool was = Theme.IsLight;
                try
                {
                    isLight.SetValue(null, true);
                    var light = Monitor("Light", T("cpu"));
                    light.BackgroundOpacity = 1;
                    var lw = Open(light);
                    // MON-105 a light body: #B45309 and #C81E1E
                    Assert.Equal((System.Windows.Media.Color.FromRgb(0xB4, 0x53, 0x09), System.Windows.Media.Color.FromRgb(0xC8, 0x1E, 0x1E)),
                                 (Brush(lw, "Fence.Warn"), Brush(lw, "Fence.Critical")));
                    var seeThrough = Monitor("Clear", T("cpu"));
                    seeThrough.BackgroundOpacity = 0.4;
                    // MON-105 a light color less than half opaque counts as dark
                    Assert.Equal(System.Windows.Media.Color.FromRgb(0xFB, 0xBF, 0x24), Brush(Open(seeThrough), "Fence.Warn"));
                }
                finally { isLight.SetValue(null, was); }
            });
        }
    }

    /// <summary>docs/specs/monitor.md through the real Pickets.exe in a sandbox (its own settings
    /// and desktop): adding monitors and Settings → System monitor.</summary>
    public class MonitorSettingsSandboxTests
    {
        [Fact]
        public void Adding_monitors_and_editing_them_in_Settings()
        {
            var sandbox = Ui.TempFolder();
            Directory.CreateDirectory(Path.Combine(sandbox, "Desktop"));
            var data = Directory.CreateDirectory(Path.Combine(sandbox, "AppData")).FullName;
            var configPath = Path.Combine(data, "config.json");
            File.WriteAllText(configPath, JsonSerializer.Serialize(new
            {
                Fences = new[] { new { Name = "system", ItemPaths = Array.Empty<string>(), Left = 120, Top = 120, Width = 300, Height = 200 } },
                Options = new { CheckForUpdates = false },
            }));
            var drives = SystemMonitor.FixedDrives().Select(d => d.Name).ToList();
            var defaults = new[] { "cpu", "memory", "gpu" }.Concat(drives.Select(d => "disk" + d)).Concat(new[] { "network", "battery" }).ToList();

            var start = new ProcessStartInfo(PicketsExe()) { UseShellExecute = false };
            start.Environment["PICKETS_SANDBOX"] = sandbox;
            using var app = Process.Start(start)!;
            try
            {
                var main = WaitForWindow(app.Id, "Pickets");
                Select(main, "Settings");
                Assert.NotNull(Retry(() => Named(main, "You don't have a system monitor yet. Add one with New system monitor."))); // MON-171 none yet
                Select(main, "Home");

                // Home → System monitor: "system" is taken (in any case), so this one is System (2).
                Invoke(Retry(() => Buttons(main).FirstOrDefault(b => b.Current.Name.StartsWith("System monitor"))));
                var two = WaitForWindow(app.Id, "System (2) system monitor");
                var saved = Retry(() => Saved(configPath, "System (2)"))!.Value;
                Assert.Null(SavedOrNull(configPath, "System")); // MON-011 "system" is taken in any case
                Assert.True(saved.GetProperty("IsMonitor").GetBoolean(), "MON-012 saved at once as a monitor");
                Assert.Equal(352, saved.GetProperty("Width").GetDouble()); // MON-012 352 wide
                Assert.True(saved.GetProperty("AutoHeight").GetBoolean(), "MON-012 Keep fitted to contents on");
                Assert.Equal(defaults, Kinds(saved)); // MON-010 MON-012 with the tiles of a new monitor

                // Settings → System monitor → New system monitor.
                Select(main, "Settings");
                Assert.NotNull(Retry(() => Named(main, "Add, remove, rename and reorder this monitor's tiles."))); // MON-171 one monitor
                Click(main, "New system monitor");
                WaitForWindow(app.Id, "System (3) system monitor");
                Assert.True(Retry(() => Saved(configPath, "System (3)"))!.Value.GetProperty("IsMonitor").GetBoolean(), "MON-011 MON-012 System (3)");
                Assert.NotNull(Retry(() => Named(main, "Choose a monitor, then add, remove, rename and reorder its tiles."))); // MON-171 several

                // Update every and Graph length: the choices, and saved at once.
                Click(main, "2 seconds  ▾"); // MON-150 2 seconds by default
                Assert.Equal(new[] { "1 second", "2 seconds", "5 seconds", "10 seconds" }, MenuChoices(app.Id)); // MON-150
                try { InvokeMenu(app.Id, "5 seconds"); }
                catch (TimeoutException) { Choose(app.Id, main, "2 seconds  ▾", "5 seconds"); } // the menu closed under us
                Assert.True(Retry(() => Option(configPath, "MonitorIntervalSeconds") == 5 ? "" : null) != null, "MON-150 MON-170 saved");
                Click(main, "2 minutes  ▾"); // MON-151 2 minutes by default
                Assert.Equal(new[] { "1 minute", "2 minutes", "5 minutes", "10 minutes" }, MenuChoices(app.Id)); // MON-151
                try { InvokeMenu(app.Id, "10 minutes"); }
                catch (TimeoutException) { Choose(app.Id, main, "2 minutes  ▾", "10 minutes"); } // the menu closed under us
                Assert.True(Retry(() => Option(configPath, "MonitorHistoryMinutes") == 10 ? "" : null) != null, "MON-151 MON-170 saved");

                // The tiles of System (2), the first monitor.
                var list = two.FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.List),
                    new PropertyCondition(AutomationElement.NameProperty, "System (2)")));
                int shown = TileCount(list);
                Click(main, "Remove CPU");
                Assert.True(Retry(() => TileCount(list) == shown - 1 ? "" : null) != null, "MON-174 the change shows on the monitor");
                Click(main, "Move Battery up");
                Toggle(main, "Show graph for Memory");
                Rename(app.Id, main, "Rename Battery", "Battery");
                Rename(app.Id, main, "Rename GPU", "  Graphics card  ");
                Rename(app.Id, main, "Rename Memory", "RAM");
                Rename(app.Id, main, "Rename RAM", "   ");
                Retry(() => Named(main, "Rename Memory")); // MON-031 back to its usual name
                Choose(app.Id, main, "Add tile  ▾", "Clock");
                var two2 = Retry(() =>
                {
                    var f = Saved(configPath, "System (2)");
                    return Kinds(f).LastOrDefault() == "clock" ? (JsonElement?)f : null;
                })!.Value;
                var expected = defaults.Where(k => k != "cpu").ToList();
                int battery = expected.IndexOf("battery");
                (expected[battery - 1], expected[battery]) = (expected[battery], expected[battery - 1]);
                expected.Add("clock");
                // MON-174 removed, moved up and added, saved
                Assert.Equal(expected, Kinds(two2));
                var tiles = two2.GetProperty("Tiles").EnumerateArray().ToList();
                var memory = tiles.Single(t => t.GetProperty("Kind").GetString() == "memory");
                // MON-031 confirming the usual name leaves it free to follow the interface language
                Assert.Equal(JsonValueKind.Null, tiles.Single(t => t.GetProperty("Kind").GetString() == "battery").GetProperty("Label").ValueKind);
                Assert.False(memory.GetProperty("Graph").GetBoolean(), "MON-174 the graph switch, saved");
                Assert.Equal(JsonValueKind.Null, memory.GetProperty("Label").ValueKind); // MON-031 an empty name is no name
                Assert.Equal("Graphics card", tiles.Single(t => t.GetProperty("Kind").GetString() == "gpu").GetProperty("Label").GetString()); // MON-031 trimmed

                // Reset System (3): rename a tile, then put the usual tiles back.
                Choose(app.Id, main, "Monitor to edit", "System (3)");
                Rename(app.Id, main, "Rename CPU", "Mine");
                Assert.True(Retry(() => Kinds(Saved(configPath, "System (3)"), labels: true).Contains("cpu:Mine") ? "" : null) != null);
                Click(main, "Reset");
                var ask = Retry(() => FindWindow(app.Id, "Reset tiles"));
                Assert.NotNull(Retry(() => ask.FindAll(TreeScope.Descendants, System.Windows.Automation.Condition.TrueCondition).Cast<AutomationElement>()
                    .FirstOrDefault(e => e.Current.Name.StartsWith("Put the usual tiles back on “System (3)”?")))); // MON-175 the question
                Click(ask, "OK");
                // MON-175 the tiles of a new monitor, without the user's names
                Assert.True(Retry(() => Kinds(Saved(configPath, "System (3)"), labels: true).SequenceEqual(defaults.Select(k => k + ":")) ? "" : null) != null,
                            "MON-175 Reset gives the usual tiles back");

                ((WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern)).Close();
                Assert.True(app.WaitForExit(20000), "Pickets didn't quit after its window was closed.");
            }
            finally
            {
                if (!app.HasExited) app.Kill();
                Ui.DeleteTempFolders();
            }
        }

        // ---------- Reading what was saved ----------

        private static JsonElement? SavedOrNull(string path, string name)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                foreach (var f in doc.RootElement.GetProperty("Fences").EnumerateArray())
                    if (f.GetProperty("Name").GetString() == name) return f.Clone();
            }
            catch (IOException) { /* being written */ }
            catch (JsonException) { /* being written */ }
            return null;
        }

        private static JsonElement Saved(string path, string name) =>
            SavedOrNull(path, name) ?? throw new ElementNotAvailableException("not saved yet");

        private static int? Option(string path, string name)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                return doc.RootElement.GetProperty("Options").GetProperty(name).GetInt32();
            }
            catch (Exception e) when (e is IOException or JsonException or KeyNotFoundException) { return null; }
        }

        private static List<string> Kinds(JsonElement fence, bool labels = false) =>
            fence.GetProperty("Tiles").EnumerateArray().Select(t =>
                t.GetProperty("Kind").GetString() + (t.TryGetProperty("Drive", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : "") +
                (labels ? ":" + (t.GetProperty("Label").ValueKind == JsonValueKind.String ? t.GetProperty("Label").GetString() : "") : "")).ToList();

        // ---------- UI Automation ----------

        private static int TileCount(AutomationElement list) =>
            list.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem)).Count;

        private static IEnumerable<AutomationElement> Buttons(AutomationElement root) =>
            root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)).Cast<AutomationElement>();

        private static AutomationElement? Named(AutomationElement root, string name) =>
            root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, name));

        private static void Invoke(AutomationElement e) => ((InvokePattern)e.GetCurrentPattern(InvokePattern.Pattern)).Invoke();

        private static void Click(AutomationElement window, string button) =>
            Invoke(Retry(() => window.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.NameProperty, button)))));

        private static void Toggle(AutomationElement window, string name) =>
            ((TogglePattern)Retry(() => window.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox),
                new PropertyCondition(AutomationElement.NameProperty, name)))).GetCurrentPattern(TogglePattern.Pattern)).Toggle();

        private static void Select(AutomationElement main, string page) =>
            ((SelectionItemPattern)Retry(() => main.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.RadioButton),
                new PropertyCondition(AutomationElement.NameProperty, page)))).GetCurrentPattern(SelectionItemPattern.Pattern)).Select();

        private static void Rename(int pid, AutomationElement main, string button, string name)
        {
            Click(main, button);
            var dialog = Retry(() => FindWindow(pid, "Rename Tile"));
            var box = Retry(() => dialog.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)));
            // MON-031 the dialog holds the tile's current name
            Assert.Equal(button.Substring("Rename ".Length), ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).Current.Value);
            ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(name);
            Click(dialog, "OK");
            Retry(() => FindWindow(pid, "Rename Tile") == null ? "" : null);
        }

        // The open menu's items (a context menu is a window of its own).
        private static IEnumerable<AutomationElement> MenuItems(int pid) =>
            AutomationElement.RootElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, pid))
                .Cast<AutomationElement>()
                .SelectMany(w => w.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem)).Cast<AutomationElement>());

        private static string[] MenuChoices(int pid) =>
            Retry(() => { var names = MenuItems(pid).Select(m => m.Current.Name).ToArray(); return names.Length > 0 ? names : null; });

        // Open a dropdown with its button and choose an item; another window taking the focus
        // closes a menu, so it opens again if the item didn't show up.
        private static void Choose(int pid, AutomationElement window, string button, string name)
        {
            for (int attempt = 1; ; attempt++)
            {
                Click(window, button);
                try { InvokeMenu(pid, name); return; }
                catch (TimeoutException) when (attempt < 3) { }
            }
        }

        private static void InvokeMenu(int pid, string name)
        {
            var item = Retry(() => MenuItems(pid).FirstOrDefault(m => m.Current.Name == name));
            Invoke(item);
            Retry(() => MenuItems(pid).Any() ? null : "");
        }

        private static AutomationElement? FindWindow(int processId, string name)
        {
            var named = new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
                new PropertyCondition(AutomationElement.NameProperty, name));
            var tops = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId)).Cast<AutomationElement>().ToList();
            return tops.Where(t => t.Current.Name == name)
                       .Concat(tops.SelectMany(t => t.FindAll(TreeScope.Descendants, named).Cast<AutomationElement>()))
                       .FirstOrDefault();
        }

        private static AutomationElement WaitForWindow(int processId, string name) =>
            Retry(() => AutomationElement.RootElement.FindFirst(TreeScope.Children, new AndCondition(
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId),
                new PropertyCondition(AutomationElement.NameProperty, name))), timeoutMs: 30000);

        private static T Retry<T>(Func<T?> attempt, int timeoutMs = 10000) where T : class
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try { if (attempt() is T found) return found; }
                catch (ElementNotAvailableException) { /* the UI changed under us; look again */ }
                if (DateTime.UtcNow > until) throw new TimeoutException("Gave up waiting for the UI.");
                Thread.Sleep(200);
            }
        }

        private static JsonElement? Retry(Func<JsonElement?> attempt, int timeoutMs = 10000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try { if (attempt() is { } found) return found; }
                catch (ElementNotAvailableException) { /* not there yet */ }
                if (DateTime.UtcNow > until) throw new TimeoutException("Gave up waiting for the saved settings.");
                Thread.Sleep(200);
            }
        }

        private static string PicketsExe()
        {
            var here = AppContext.BaseDirectory;
            var dir = new DirectoryInfo(here);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            if (dir == null) throw new FileNotFoundException("Couldn't find the repository root from " + here);
            var config = new DirectoryInfo(here.TrimEnd('\\')).Parent!.Name;
            var exe = Path.Combine(dir.FullName, "Pickets", "bin", config, "net8.0-windows", "Pickets.exe");
            if (!File.Exists(exe)) throw new FileNotFoundException("Build Pickets first.", exe);
            return exe;
        }
    }
}
