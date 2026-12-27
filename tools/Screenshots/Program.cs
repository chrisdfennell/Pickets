// Renders the README screenshots from the real Pickets UI, filled with neutral demo content
// (built-in Windows apps and made-up documents in a temp folder), so nobody's own desktop ends
// up in the docs. Usage: dotnet run --project tools/Screenshots -- Pickets/Docs [path to ffmpeg.exe]
// The pictures are written as WebP by ffmpeg: grass in a PNG takes megabytes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Pickets;
using Pickets.Services;

internal static class Program
{
    private const double Dpi = 144; // render at 1.5x for crisp images
    private static string _outDir = ".";
    private static string _demo = "";
    private static string _ffmpeg = "ffmpeg";

    [STAThread]
    private static void Main(string[] args)
    {
        _outDir = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
        Directory.CreateDirectory(_outDir);
        if (args.Length > 1) _ffmpeg = args[1];

        var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        // Same order as App.xaml: the color palette first, then the menu styles that use it.
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/Pickets;component/Themes/Palette.Dark.xaml")
        });
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/Pickets;component/Themes/DarkMenu.xaml")
        });
        app.Dispatcher.BeginInvoke(Run);
        app.Run();
    }

    private static void Run()
    {
        try
        {
            _demo = CreateDemoFolder();
            // System monitors show made-up readings, never this PC's own (its address, drives…).
            SystemMonitor.ShowFixed(Array.Empty<SystemSnapshot>());
            var fences = BuildFences();
            var monitors = BuildMonitors();
            SystemMonitor.ShowFixed(DemoReadings()); // a minute of history for the graphs

            // Icons load on a background thread; give them time to arrive.
            After(TimeSpan.FromSeconds(4), () =>
            {
                SaveDesktop(fences, "screenshot-desktop.webp", search: null);
                SaveDesktop(fences, "screenshot-search.webp", search: "no");
                FenceWindow Fence(string name) => fences.First(f => f.FenceName == name);
                SaveCloseUp("screenshot-sort.webp", 1080, 580, (Fence("Apps"), 50, 145), (Fence("Documents"), 510, 50), (Fence("System"), 510, 360));
                SaveCloseUp("screenshot-portal.webp", 620, 360, (Fence("Projects"), 50, 50));
                SaveCloseUp("screenshot-tabs.webp", 620, 480, (Fence("Archive"), 50, 40), (Fence("Documents"), 50, 130));
                SaveWelcome("screenshot-welcome.webp");
                SaveAppWindow(fences, "screenshot-app.webp");
                SaveAlone(fences, monitors, "dark");
                SaveMonitorSettings(fences.First(f => f.FenceName == "PC"), "fence-monitor-settings-dark.webp", alone: true);
                UsePalette("Light");
                SaveAppWindow(fences, "screenshot-app-light.webp");
                foreach (var f in fences.Concat(monitors)) f.ApplyTheme();
                SaveAlone(fences, monitors, "light");
                SaveMonitorSettings(fences.First(f => f.FenceName == "PC"), "fence-monitor-settings-light.webp", alone: true);
                UsePalette("Dark");
                foreach (var f in fences.Concat(monitors)) f.ApplyTheme();
                SaveQuickLook(fences, "screenshot-quicklook.webp");
                SaveMonitors(monitors, "screenshot-monitor.webp");
                SaveMonitorSettings(monitors[0], "screenshot-monitor-settings.webp");
                foreach (var f in fences.Concat(monitors)) f.Close();
                Console.WriteLine("Saved screenshots to " + _outDir);
                System.Windows.Application.Current.Shutdown();
            });
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            System.Windows.Application.Current.Shutdown(1);
        }
    }

    // ---------- Demo content ----------

    private static string CreateDemoFolder()
    {
        var root = Path.Combine(Path.GetTempPath(), "PicketsScreenshots");
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        Directory.CreateDirectory(root);

        DrawLandscape(Path.Combine(root, "Mountains.png"));

        // Believable sizes and "last changed" times, for the list view's size · date column.
        var now = DateTime.Now;
        foreach (var (name, kb, ago) in new[]
                 {
                     ("Quarterly Report.pdf", 48, TimeSpan.FromMinutes(12)),
                     ("Site Tour.mp4", 126, TimeSpan.FromHours(2)),
                     ("Meeting Notes.txt", 3, TimeSpan.FromHours(5)),
                     ("Interview.mp3", 2310, TimeSpan.FromDays(2)),
                     ("Lease.pdf", 214, TimeSpan.FromDays(6)),
                     ("Team Photo.jpg", 3480, TimeSpan.FromDays(19)),
                     ("Design Assets.zip", 18200, TimeSpan.FromDays(41)),
                 })
        {
            var path = Path.Combine(root, name);
            File.WriteAllBytes(path, new byte[kb * 1024]);
            File.SetLastWriteTime(path, now - ago);
        }
        File.SetLastWriteTime(Path.Combine(root, "Mountains.png"), now - TimeSpan.FromDays(3));

        var projects = Directory.CreateDirectory(Path.Combine(root, "Projects")).FullName;
        foreach (var dir in new[] { "Website Redesign", "Mobile App", "Annual Review" })
            Directory.CreateDirectory(Path.Combine(projects, dir));
        foreach (var file in new[] { "Agenda.pdf", "Timeline.txt", "Notes.txt" })
            File.WriteAllText(Path.Combine(projects, file), "");

        // In a folder of their own, so Recent files doesn't list them.
        var home = Directory.CreateDirectory(Path.Combine(root, "Home")).FullName;
        foreach (var file in WeekendFiles.Concat(MusicFiles).Concat(ArchiveFiles)) File.WriteAllText(Path.Combine(home, file), "");

        // Shortcuts to apps every Windows PC has.
        var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var sys = Environment.SystemDirectory;
        var apps = new (string name, string target)[]
        {
            ("Microsoft Edge", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe")),
            ("File Explorer", Path.Combine(win, "explorer.exe")),
            ("Notepad", Path.Combine(sys, "notepad.exe")),
            ("Calculator", Path.Combine(sys, "calc.exe")),
            ("Command Prompt", Path.Combine(sys, "cmd.exe")),
            ("Task Manager", Path.Combine(sys, "Taskmgr.exe")),
        };
        var appsDir = Directory.CreateDirectory(Path.Combine(root, "Apps")).FullName;
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        foreach (var (name, target) in apps.Where(a => File.Exists(a.target)))
        {
            dynamic link = shell.CreateShortcut(Path.Combine(appsDir, name + ".lnk"));
            link.TargetPath = target;
            link.Save();
        }
        return root;
    }

    private static readonly string[] WeekendFiles = { "Garden Plan.pdf", "Paint Colors.txt", "Mower Manual.pdf", "Seed List.txt", "Shed Drawings.zip", "Picnic.txt" };
    private static readonly string[] MusicFiles = { "Porch Songs.mp3", "Slow Sunday.mp3", "Rain Radio.mp3" };
    private static readonly string[] ArchiveFiles = { "Old Invoices.zip", "Taxes 2024.pdf", "Last Year's Garden.pdf", "Warranty.pdf" };

    private static List<FenceWindow> BuildFences()
    {
        string D(string name) => Path.Combine(_demo, name);
        var appLinks = Directory.GetFiles(Path.Combine(_demo, "Apps"), "*.lnk").OrderBy(p => p).ToList();

        var models = new[]
        {
            new FenceModel { Name = "Apps", ItemPaths = appLinks, Left = 60, Top = 60, Width = 430, Height = 290 },
            new FenceModel
            {
                Name = "Documents", AccentColor = "#3B82F6", Left = 530, Top = 60, Width = 520, Height = 290,
                ItemPaths = new[] { "Quarterly Report.pdf", "Site Tour.mp4", "Interview.mp3", "Meeting Notes.txt",
                                    "Lease.pdf", "Design Assets.zip", "Team Photo.jpg", "Mountains.png" }.Select(D).ToList(),
                // Tabs: work files on the first tab, personal ones on the second.
                Tabs = new List<FenceTab>
                {
                    new() { Name = "Work" },
                    new() { Name = "Personal", ItemPaths = new[] { "Team Photo.jpg", "Mountains.png" }.Select(D).ToList() }
                }
            },
            new FenceModel
            {
                Name = "System", AccentColor = "#14B8A6", Left = 60, Top = 390, Width = 430, Height = 170,
                ItemPaths = new List<string>
                {
                    "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", // This PC
                    "shell:::{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}", // Network
                    "shell:::{645FF040-5081-101B-9F08-00AA002F954E}", // Recycle Bin
                }
            },
            new FenceModel
            {
                Name = "Projects", IsPortal = true, FolderPath = D("Projects"), AccentColor = "#A16207",
                Left = 530, Top = 390, Width = 520, Height = 260
            },
            new FenceModel
            {
                Name = "Archive", Collapsed = true, Left = 1090, Top = 60, Width = 300, Height = 200,
                ItemPaths = ArchiveFiles.Select(f => Path.Combine(_demo, "Home", f)).ToList()
            },
            // List view: one row per item with its size and date, like the Recent files fence.
            new FenceModel
            {
                Name = "Recent files", IsPortal = true, FolderPath = _demo, View = FenceView.List,
                Sort = FenceSort.DateModified, PortalFilter = ".pdf .txt .mp3 .mp4 .jpg .png .zip",
                Left = 1090, Top = 130, Width = 300, Height = 330
            },
            // A picture behind the icons.
            new FenceModel
            {
                Name = "Photos", BackgroundMedia = D("Mountains.png"), BackgroundDim = 0.4,
                ItemPaths = new[] { "Mountains.png", "Team Photo.jpg" }.Select(D).ToList(), Left = -5000, Top = 0, Width = 380, Height = 250
            },
            new FenceModel
            {
                Name = "Weekend", AccentColor = "#4D7C0F", Left = -5000, Top = 0, Width = 430, Height = 290,
                ItemPaths = WeekendFiles.Select(f => Path.Combine(_demo, "Home", f)).ToList()
            },
            new FenceModel
            {
                Name = "Music", AccentColor = "#B45309", Left = -5000, Top = 0, Width = 340, Height = 180,
                ItemPaths = MusicFiles.Select(f => Path.Combine(_demo, "Home", f)).ToList()
            },
            // A system monitor in list view.
            new FenceModel
            {
                Name = "PC", IsMonitor = true, View = FenceView.List, Left = 1090, Top = 490, Width = 300, Height = 160,
                Tiles = Tiles(MonitorMetrics.Cpu, MonitorMetrics.Memory, MonitorMetrics.Gpu, MonitorMetrics.Network)
            },
        };
        return Open(models);
    }

    private static List<MonitorTileConfig> Tiles(params string[] kinds) =>
        kinds.Select(k => k.StartsWith("disk:") ? new MonitorTileConfig { Kind = MonitorMetrics.Disk, Drive = k[5..] }
                                                : new MonitorTileConfig { Kind = k }).ToList();

    // The system monitor screenshot: a full monitor with every kind of graph, and a compact one.
    private static List<FenceWindow> BuildMonitors()
    {
        var models = new[]
        {
            new FenceModel
            {
                // Sized by hand: fitting to contents needs a window on a screen.
                Name = "System", IsMonitor = true, Left = 50, Top = 50, Width = 520, Height = 392,
                Tiles = Tiles(MonitorMetrics.Cpu, MonitorMetrics.Memory, MonitorMetrics.Gpu,
                              MonitorMetrics.Cores, MonitorMetrics.Network, MonitorMetrics.DiskIo,
                              "disk:C:", "disk:D:", MonitorMetrics.Battery)
            },
            new FenceModel
            {
                Name = "At a glance", IsMonitor = true, View = FenceView.List, AccentColor = "#14B8A6",
                Left = 610, Top = 50, Width = 400, Height = 190,
                Tiles = Tiles(MonitorMetrics.Clock, MonitorMetrics.NetInfo, MonitorMetrics.Cpu, MonitorMetrics.Memory, MonitorMetrics.Battery)
            },
        };
        return Open(models);
    }

    // A minute of believable, gently changing readings (oldest first). Drive D: is nearly full,
    // so the warning color shows.
    private static IEnumerable<SystemSnapshot> DemoReadings()
    {
        const long GB = 1024L * 1024 * 1024;
        var rnd = new Random(42);
        for (int i = 0; i < 60; i++)
        {
            double t = i / 60.0 * Math.PI * 2;
            double cpu = 24 + 12 * Math.Sin(t * 3) + rnd.NextDouble() * 6;
            yield return new SystemSnapshot
            {
                CpuPercent = cpu,
                Processors = 12,
                CoreLoads = Enumerable.Range(0, 12).Select(c => Math.Clamp(cpu + 30 * Math.Sin(c * 1.7 + i / 4.0), 2, 98)).ToList(),
                MemoryUsed = (ulong)((9.4 + 0.3 * Math.Sin(t)) * GB),
                MemoryTotal = 16UL * (ulong)GB,
                GpuPercent = 38 + 22 * Math.Sin(t * 2 + 1) + rnd.NextDouble() * 4,
                Drives = new[]
                {
                    new DriveSample("C:", "Windows", 1000 * GB, 412 * GB),
                    new DriveSample("D:", "Games", 2000 * GB, 168 * GB),
                },
                DiskReadBytesPerSec = (6 + 5 * Math.Max(0, Math.Sin(t * 4))) * 1024 * 1024,
                DiskWriteBytesPerSec = (1.5 + rnd.NextDouble()) * 1024 * 1024,
                NetDownBytesPerSec = (2.4 + 1.4 * Math.Sin(t * 2.5) + rnd.NextDouble()) * 1024 * 1024,
                NetUpBytesPerSec = (280 + 90 * rnd.NextDouble()) * 1024,
                NetName = "Wi-Fi",
                NetAddress = "192.168.1.24",
                Battery = new BatterySample(76, PluggedIn: false, Charging: false, SecondsLeft: 3 * 3600 + 12 * 60),
            };
        }
    }

    private static List<FenceWindow> Open(IEnumerable<FenceModel> models)
    {
        var windows = new List<FenceWindow>();
        foreach (var m in models)
        {
            var w = new FenceWindow(m);
            // Where it goes in the picture. Read before moving off-screen, which updates the model.
            w.Tag = new Point(m.Left, m.Top);
            // Off-screen: rendered to bitmaps, never seen on the real desktop. Moved after Show,
            // since a fence places itself where its model says once its window exists.
            w.Show();
            w.Left = -30000 + _opened++ * 2000;
            w.Top = -30000;
            windows.Add(w);
        }
        return windows;
    }

    // ---------- Rendering ----------

    private static int _opened;

    private const double SceneW = 1440, SceneH = 720;

    // The website's backyard, so the pictures of the app match the page they stand on.
    private static readonly Lazy<BitmapSource> Wallpaper = new(() =>
    {
        var picture = new BitmapImage(); // WebP: Windows' own codec
        picture.BeginInit();
        picture.UriSource = new Uri(FindRepoFile(Path.Combine("site", "yard", "wallpaper-day.webp")));
        picture.CacheOption = BitmapCacheOption.OnLoad;
        picture.EndInit();
        return picture;
    });

    private static Canvas Scene() => new()
    {
        Width = SceneW,
        Height = SceneH,
        Background = new ImageBrush(Wallpaper.Value) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Bottom }
    };

    // A few of the fences by themselves, closer up, each where it is told to stand.
    private static void SaveCloseUp(string file, double width, double height, params (FenceWindow Fence, double X, double Y)[] fences)
    {
        // A focused tile would show its keyboard outline.
        System.Windows.Input.Keyboard.ClearFocus();
        Flush();
        var scene = Scene();
        scene.Width = width;
        scene.Height = height;
        foreach (var (fence, x, y) in fences)
            Place(scene, Snapshot(fence), new Point(x, y), fence.ActualWidth, fence.ActualHeight);
        Save(scene, file);
    }

    // Every fence by itself on nothing, for the website: there the page's own lawn shows through it.
    private static void SaveAlone(List<FenceWindow> fences, List<FenceWindow> monitors, string theme)
    {
        System.Windows.Input.Keyboard.ClearFocus();
        Flush();
        void Alone(FenceWindow f, string name) => Write((BitmapSource)Snapshot(f, 2).Source, $"fence-{name}-{theme}.webp");
        foreach (var f in fences) Alone(f, f.FenceName.ToLowerInvariant().Replace(' ', '-'));
        Alone(monitors[0], "monitor");
        Alone(monitors[1], "at-a-glance");

        // The search box, and the two fences it leaves something standing in.
        foreach (var f in fences) f.ApplySearch("no");
        Flush();
        foreach (var name in new[] { "Apps", "Documents" }) Alone(fences.First(f => f.FenceName == name), name.ToLowerInvariant() + "-search");
        var search = OpenSearch(fences, "no");
        SaveCard(Detach(search), 560, $"fence-searchbox-{theme}.webp");
        search.Close();
        foreach (var f in fences) f.ApplySearch(null);

        var look = OpenQuickLook(fences);
        SaveCard(Detach(look), 860, $"fence-quicklook-{theme}.webp", 560);
        look.Close();
    }

    // A dialog's content by itself, 2x, on nothing.
    private static void SaveCard(FrameworkElement card, double width, string file, double height = double.NaN)
    {
        // The dialog keeps room around it for its shadow; on the website the page casts the shadow.
        card.Margin = new Thickness(0);
        card.Effect = null;
        var scene = new Canvas { Width = width };
        Place(scene, card, new Point(0, 0), width, height);
        scene.Measure(new Size(width, 2000));
        scene.Arrange(new Rect(0, 0, width, 2000));
        scene.UpdateLayout();
        Flush();
        var bmp = new RenderTargetBitmap((int)(width * 2), (int)Math.Ceiling(card.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        bmp.Render(scene);
        Write(bmp, file);
    }

    private static SearchWindow OpenSearch(List<FenceWindow> fences, string text)
    {
        var dlg = new SearchWindow(fences);
        if (dlg.FindName("QueryBox") is TextBox q) { q.Text = text; q.CaretIndex = text.Length; }
        return dlg;
    }

    private static void SaveDesktop(List<FenceWindow> fences, string file, string? search)
    {
        foreach (var f in fences) f.ApplySearch(search);
        Flush();

        var scene = Scene();
        foreach (var f in fences)
            Place(scene, Snapshot(f), (Point)f.Tag, f.ActualWidth, f.ActualHeight);

        if (search != null)
        {
            var dlg = OpenSearch(fences, search);
            var card = Detach(dlg);
            Place(scene, card, new Point((SceneW - 560) / 2, 150), 560, double.NaN);
            dlg.Close();
        }

        Save(scene, file);
        foreach (var f in fences) f.ApplySearch(null);
    }

    // The main window (Home page), loaded from its XAML with these demo fences listed. The
    // real window can't be created here: its constructor takes over the desktop.
    private static Window LoadHub(double height)
    {
        var xamlPath = FindRepoFile(Path.Combine("Pickets", "MainWindow.xaml"));
        var xaml = File.ReadAllText(xamlPath).Replace("x:Class=\"Pickets.MainWindow\"", "");
        // The app's own namespaces need its assembly named outside of it.
        xaml = Regex.Replace(xaml, @"""(clr-namespace:Pickets[\w.]*)""", "\"$1;assembly=Pickets\"");
        xaml = Regex.Replace(xaml, @"\s(Click|Checked|PreviewKeyDown|GotKeyboardFocus|LostKeyboardFocus)=""[^""]*""", "");
        xaml = xaml.Replace("Source=\"Themes/HubStyles.xaml\"", "Source=\"pack://application:,,,/Pickets;component/Themes/HubStyles.xaml\"");
        var w = (Window)XamlReader.Parse(xaml);
        w.Width = 1080; w.Height = height;
        w.Left = -40000; w.Top = -40000;
        w.Show();
        ((TextBlock)w.FindName("SidebarVersion")).Text = ""; // would go stale with every release
        return w;
    }

    private static void SaveAppWindow(List<FenceWindow> fences, string file)
    {
        var w = LoadHub(720);

        T Find<T>(string name) where T : class => (w.FindName(name) as T)!;
        Brush B(string c) => (Brush)new BrushConverter().ConvertFromString(c)!;
        Brush R(string key) => (Brush)System.Windows.Application.Current.FindResource(key); // current palette
        Find<Button>("ToggleAllButton").Content = "Hide all fences";
        Find<TextBlock>("SearchTileHint").Text = "Find any item (Ctrl⁠+⁠Alt⁠+⁠F)"; // as the app shows it: never split
        Find<Button>("ProfileButton").Content = "Work  ▾"; // a desktop profile in use

        var rows = fences.Select(f => new MainWindow.FenceRow(f)
        {
            Name = f.FenceName,
            Details = f.IsPortal ? $"Folder portal · {f.ItemCount} items"
                    : f.IsMonitor ? "System monitor · " + f.MonitorSummary
                    : f.TabCount > 0 ? $"{f.ItemCount} items · {f.TabCount} tabs" : $"{f.ItemCount} items",
            Swatch = string.IsNullOrEmpty(f.AccentColor) ? R("Hub.Swatch") : B(f.AccentColor!),
            State = f.IsCollapsed ? "Rolled up" : "Shown",
            StateBrush = f.IsCollapsed ? R("Hub.StateRolled") : R("Hub.StateShown"),
            ShowLabel = "Close"
        }).ToList();
        Find<ItemsControl>("FenceList").ItemsSource = rows;
        Find<TextBlock>("SummaryText").Text =
            $"{rows.Count} fences · {fences.Where(f => !f.IsPortal && !f.IsMonitor).Sum(f => f.ItemCount)} desktop items";
        Flush();

        var root = (FrameworkElement)w.Content;
        Save(root, file);
        w.Close();
    }

    // Two system monitors over the wallpaper.
    private static void SaveMonitors(List<FenceWindow> monitors, string file)
    {
        // A focused tile would show its keyboard outline: nothing here has seen a mouse.
        System.Windows.Input.Keyboard.ClearFocus();
        Flush();
        var scene = Scene();
        scene.Width = 1060;
        scene.Height = monitors.Max(m => ((Point)m.Tag).Y + m.ActualHeight) + 50;
        foreach (var m in monitors)
            Place(scene, Snapshot(m), (Point)m.Tag, m.ActualWidth, m.ActualHeight);
        Save(scene, file);
    }

    // Settings → System monitor, editing a monitor's tiles. Alone: only that part of a narrow window, to be read when small.
    private static void SaveMonitorSettings(FenceWindow monitor, string file, bool alone = false)
    {
        var w = LoadHub(1340);
        if (alone) w.Width = 860;
        T Find<T>(string name) where T : class => (w.FindName(name) as T)!;

        Find<RadioButton>("NavSettings").IsChecked = true;
        Find<FrameworkElement>("HomePage").Visibility = Visibility.Collapsed;
        var page = Find<StackPanel>("SettingsPage");
        page.Visibility = Visibility.Visible;
        page.DataContext = new AppOptions();

        // Just the page title and the System monitor section (its heading and two cards).
        int start = page.Children.IndexOf(Find<FrameworkElement>("MonitorSection"));
        for (int i = 0; i < page.Children.Count; i++)
            page.Children[i].Visibility = i < 2 || (i >= start && i <= start + 2) ? Visibility.Visible : Visibility.Collapsed;

        Find<Button>("MonitorIntervalButton").Content = "2 seconds  ▾";
        Find<Button>("MonitorHistoryButton").Content = "2 minutes  ▾";
        Find<Button>("MonitorPickButton").Content = monitor.FenceName + "  ▾";
        Find<TextBlock>("MonitorTilesHint").Text = "Choose a monitor, then add, remove, rename and reorder its tiles.";
        var labels = new Dictionary<string, string> { ["C:"] = "Windows", ["D:"] = "Games" };
        var tiles = monitor.MonitorConfig;
        Find<ItemsControl>("MonitorTileList").ItemsSource = tiles
            .Select((t, i) => new MainWindow.MonitorTileRow(t, i, tiles.Count, t.Drive != null ? labels.GetValueOrDefault(t.Drive) : null, (_, __) => { }))
            .ToList();
        Flush();

        if (alone)
        {
            var root = (FrameworkElement)w.Content;
            FrameworkElement first = (FrameworkElement)page.Children[start], last = (FrameworkElement)page.Children[start + 2];
            var from = first.TranslatePoint(new Point(0, 0), root);
            var to = last.TranslatePoint(new Point(last.ActualWidth, last.ActualHeight), root);
            const int room = 20;
            var all = new RenderTargetBitmap((int)(root.ActualWidth * 2), (int)(root.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
            all.Render(root);
            Write(new CroppedBitmap(all, new Int32Rect((int)(from.X - room) * 2, (int)(from.Y - room) * 2,
                                                       (int)(to.X - from.X + 2 * room) * 2, (int)(to.Y - from.Y + 2 * room) * 2)), file);
        }
        else Save((FrameworkElement)w.Content, file);
        w.Close();
    }

    // Quick Look previewing the landscape.
    private static QuickLookWindow OpenQuickLook(List<FenceWindow> fences)
    {
        var docs = fences.First(f => f.FenceName == "Documents");
        var items = docs.SearchableItems().Select(x => x.Item).ToList();
        foreach (var i in items) i.Icon ??= Pickets.Services.IconHelper.GetImageSourceForPath(i.Path);
        int index = items.FindIndex(i => i.Path.EndsWith("Mountains.png", StringComparison.OrdinalIgnoreCase));

        var ql = new QuickLookWindow(items, index) { Width = 860, Height = 560 };
        ql.Show();
        ql.Left = -50000; ql.Top = -50000;
        // The real header shows the file's folder; here that's a temp path with the user's name.
        if (ql.FindName("DetailsText") is TextBlock details)
            details.Text = Regex.Replace(details.Text, @" · [A-Za-z]:\\.*$", " · Pictures");
        Flush();
        return ql;
    }

    // Quick Look over the desktop scene.
    private static void SaveQuickLook(List<FenceWindow> fences, string file)
    {
        var ql = OpenQuickLook(fences);
        var scene = Scene();
        foreach (var f in fences)
            Place(scene, Snapshot(f), (Point)f.Tag, f.ActualWidth, f.ActualHeight);
        var dim = new System.Windows.Shapes.Rectangle { Width = SceneW, Height = SceneH, Fill = new SolidColorBrush(Color.FromArgb(90, 0, 0, 0)) };
        scene.Children.Add(dim);
        var card = (FrameworkElement)ql.Content;
        ql.Content = null;
        Place(scene, card, new Point((SceneW - 860) / 2, (SceneH - 560) / 2 + 10), 860, 560);
        Save(scene, file);
        ql.Close();
    }

    // Swap the app's color palette (first merged dictionary, as in App.xaml).
    private static void UsePalette(string name)
    {
        var dicts = System.Windows.Application.Current.Resources.MergedDictionaries;
        dicts[0] = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/Pickets;component/Themes/Palette.{name}.xaml")
        };
        // Fences paint their own title bars and ask the app which theme it is.
        typeof(Theme).GetProperty(nameof(Theme.IsLight))!.SetValue(null, name == "Light");
        Flush();
    }

    private static string FindRepoFile(string relative)
    {
        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, relative);
            if (File.Exists(candidate)) return candidate;
        }
        throw new FileNotFoundException("Run this from the repository: couldn't find " + relative);
    }

    private static void Save(FrameworkElement element, string file)
    {
        var bmp = new RenderTargetBitmap((int)(element.ActualWidth * Dpi / 96), (int)(element.ActualHeight * Dpi / 96), Dpi, Dpi, PixelFormats.Pbgra32);
        bmp.Render(element);
        Write(bmp, file);
    }

    // A simple summer landscape, drawn here so the demo has a real picture that's free to publish.
    private static void DrawLandscape(string path)
    {
        const int w = 1600, h = 1000;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(new GradientStopCollection
            {
                new(Color.FromRgb(0x6F, 0xA8, 0xC4), 0.0), new(Color.FromRgb(0xB9, 0xD9, 0xE0), 0.45),
                new(Color.FromRgb(0xF7, 0xE3, 0xA8), 0.8), new(Color.FromRgb(0xF6, 0xC9, 0x6B), 1.0),
            }, 90), null, new Rect(0, 0, w, h));
            dc.DrawEllipse(new RadialGradientBrush(Color.FromRgb(0xFF, 0xF7, 0xC2), Color.FromArgb(0, 0xFF, 0xF0, 0xB0)),
                           null, new Point(w * 0.62, h * 0.66), 280, 280);
            var rnd = new Random(7);
            foreach (var (baseline, color) in new[] { (0.62, "#8DAE9B"), (0.72, "#5E8F62"), (0.82, "#3E7336"), (0.9, "#234A24") })
            {
                var g = new StreamGeometry();
                using (var ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(0, h), true, true);
                    for (int x = 0; x <= w; x += 80)
                        ctx.LineTo(new Point(x, h * baseline - 60 * Math.Sin(x / 260.0 + baseline * 9) - rnd.Next(0, 30)), true, true);
                    ctx.LineTo(new Point(w, h), true, true);
                }
                dc.DrawGeometry((Brush)new BrushConverter().ConvertFromString(color)!, null, g);
            }
        }
        var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(path);
        enc.Save(fs);
    }

    private static void SaveWelcome(string file)
    {
        var dlg = new WelcomeDialog();
        var content = Detach(dlg);
        var card = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x1B, 0x1B, 0x20)),
            CornerRadius = new CornerRadius(12),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x3B, 0x3B, 0x46)),
            BorderThickness = new Thickness(1),
            Width = 560,
            Child = content,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 30, ShadowDepth = 0, Opacity = 0.6 }
        };
        var scene = Scene();
        scene.Width = 760;
        scene.Height = 550;
        Place(scene, card, new Point(100, 60), 560, double.NaN);
        Save(scene, file);
        dlg.Close();
    }

    // Moves a window's content into the scene (for dialogs whose bindings don't need the window).
    private static FrameworkElement Detach(Window w)
    {
        var content = (FrameworkElement)w.Content;
        w.Content = null;
        // Window-level resources (styles) stay reachable from the detached tree.
        foreach (var key in w.Resources.Keys) content.Resources[key] = w.Resources[key];
        foreach (var md in w.Resources.MergedDictionaries) content.Resources.MergedDictionaries.Add(md);
        return content;
    }

    // Renders the window's content element (rendering a transparent, off-screen Window itself
    // comes out empty).
    private static Image Snapshot(Window w, double scale = Dpi / 96)
    {
        var root = (FrameworkElement)w.Content;
        var bmp = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth * scale),
                                         (int)Math.Ceiling(root.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bmp.Render(root);
        return new Image { Source = bmp, Width = root.ActualWidth, Height = root.ActualHeight };
    }

    private static void Place(Canvas scene, FrameworkElement e, Point at, double w, double h)
    {
        if (!double.IsNaN(w)) e.Width = w;
        if (!double.IsNaN(h)) e.Height = h;
        Canvas.SetLeft(e, at.X);
        Canvas.SetTop(e, at.Y);
        scene.Children.Add(e);
    }

    private static void Save(Canvas scene, string file)
    {
        scene.Measure(new Size(scene.Width, scene.Height));
        scene.Arrange(new Rect(0, 0, scene.Width, scene.Height));
        scene.UpdateLayout();
        Flush();

        var bmp = new RenderTargetBitmap((int)(scene.Width * Dpi / 96), (int)(scene.Height * Dpi / 96), Dpi, Dpi, PixelFormats.Pbgra32);
        bmp.Render(scene);
        Write(bmp, file);
    }

    private static void Write(BitmapSource picture, string file)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(picture));
        using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(_ffmpeg,
            $"-y -hide_banner -loglevel error -f png_pipe -i - -c:v libwebp -quality 86 -compression_level 6 \"{Path.Combine(_outDir, file)}\"")
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true })!;
        using (var png = new MemoryStream())
        {
            enc.Save(png);
            p.StandardInput.BaseStream.Write(png.GetBuffer(), 0, (int)png.Length);
        }
        p.StandardInput.Close();
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException("ffmpeg couldn't write " + file);
    }

    // Let pending layout/render/binding work run.
    private static void Flush() =>
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static void After(TimeSpan delay, Action action)
    {
        var t = new DispatcherTimer { Interval = delay };
        t.Tick += (_, __) => { t.Stop(); action(); };
        t.Start();
    }
}
