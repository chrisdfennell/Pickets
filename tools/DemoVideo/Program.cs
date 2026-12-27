// Records the README and website demos: real fence windows play a scripted sequence in front of the
// website's backyard, and every frame is drawn from those windows and piped to ffmpeg.
//  - pickets-tour: fences, tabs, roll-up, search, Quick Look, the system monitor, backgrounds,
//    light and dark (Tour.cs)
//  - backgrounds-demo: fence picture and video backgrounds (below)
// All media is generated here (a drawn landscape, an ffmpeg animation, made-up monitor
// readings), so nothing personal or copyrighted ends up in the docs.
//
// Usage: dotnet run --project tools/DemoVideo -- <output dir> [path to ffmpeg.exe] [--tour | --backgrounds]
// Writes <name>.mp4 and <name>.gif for both clips (or just the one asked for). The windows show at the
// top left of the main screen for about a minute; they may be covered, or on a desktop of their own.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Path = System.IO.Path;
using System.Windows.Threading;
using Pickets;

internal static class Program
{
    internal const int SceneX = 40, SceneY = 40, SceneW = 1280;
    internal static int SceneH = 720;
    private const double Seconds = 17;

    internal static string _out = ".";
    private static string _ffmpeg = "ffmpeg";
    internal static string _work = "";
    private static Window? _scene;
    private static TextBlock? _caption;
    private static Border? _pill;
    internal static readonly List<FenceWindow> _fences = new();
    // Windows shown over the fences (search, Quick Look): kept above them while recording.
    internal static readonly List<Window> _overlays = new();

    [STAThread]
    private static void Main(string[] args)
    {
        var positional = args.Where(a => !a.StartsWith("--")).ToList();
        _out = Path.GetFullPath(positional.Count > 0 ? positional[0] : ".");
        if (positional.Count > 1) _ffmpeg = positional[1];
        bool tour = !args.Contains("--backgrounds"), backgrounds = !args.Contains("--tour");
        Directory.CreateDirectory(_out);
        _work = Path.Combine(Path.GetTempPath(), "PicketsDemo");
        if (Directory.Exists(_work)) Directory.Delete(_work, true);
        Directory.CreateDirectory(_work);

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
        // One clip after the other; each cleans up its windows before the next starts.
        Action finish = () => System.Windows.Application.Current.Shutdown();
        Action next = tour ? () => Tour.Run(finish) : finish;
        app.Dispatcher.BeginInvoke(backgrounds ? () => Run(next) : next);
        app.Run();
    }

    private static void Run(Action then)
    {
        var picture = DrawLandscape(Path.Combine(_work, "landscape.png"));
        var video = Path.Combine(_work, "aurora.mp4");
        Ffmpeg($"-y -f lavfi -i \"gradients=s=960x540:c0=0x1f4d2b:c1=0x7fae3f:c2=0xf0b429:c3=0x4f97b3:n=4:speed=0.015:duration=20:rate=30\" " +
               $"-c:v libx264 -pix_fmt yuv420p \"{video}\"");

        // Two fences side by side fill the clip: on the website it lies on the lawn like a fence.
        SceneH = 560;
        ShowScene();
        var items = DemoItems();
        var photos = AddFence(new FenceModel { Name = "Photos", ItemPaths = items.photos, Width = SceneW / 2, Height = SceneH }, 0, 0);
        var media = AddFence(new FenceModel { Name = "Media", ItemPaths = items.media, Width = SceneW / 2, Height = SceneH, AccentColor = "#A16207" }, SceneW / 2, 0);
        Pin();

        // Scripted timeline (seconds from the start of recording).
        var steps = new List<(double at, Action act)>
        {
            (0.0, () => Caption("Give any fence a picture background…")),
            (1.2, () => Set(photos, m => { m.BackgroundMedia = picture; m.BackgroundDim = 0.2; })),
            (3.4, () => Caption("…or a looping video")),
            (4.4, () => Set(media, m => { m.BackgroundMedia = video; m.BackgroundDim = 0.2; })),
            (6.6, () => Caption("Backgrounds follow the fence's transparency")),
            (12.0, () => Caption("Darken them to keep labels readable")),
            (12.8, () => Set(photos, m => m.BackgroundDim = 0.55)),
            (13.6, () => Set(photos, m => m.BackgroundDim = 0.0)),
            (14.4, () => Set(photos, m => m.BackgroundDim = 0.2)),
            (15.0, () => Caption("Fill, Fit or Stretch")),
            (15.6, () => Set(photos, m => m.BackgroundFit = FenceBackgroundFit.Fit)),
            (16.3, () => Set(photos, m => m.BackgroundFit = FenceBackgroundFit.Fill)),
        };
        // Fade both backgrounds down and back up, between 7.4s and 11.4s.
        for (int i = 0; i <= 40; i++)
        {
            double t = i / 40.0;
            double opacity = 0.92 - 0.62 * Math.Sin(Math.PI * t); // 0.92 → 0.30 → 0.92
            steps.Add((7.4 + 4 * t, () => { Set(photos, m => m.BackgroundOpacity = opacity); Set(media, m => m.BackgroundOpacity = opacity); }));
        }

        // Let the video and icons load before recording starts.
        After(2.5, () =>
        {
            var rec = StartRecording("backgrounds-demo");
            var clock = Stopwatch.StartNew();
            var pending = steps.OrderBy(s => s.at).ToList();
            var tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
            tick.Tick += (_, __) =>
            {
                double now = clock.Elapsed.TotalSeconds;
                while (pending.Count > 0 && pending[0].at <= now) { pending[0].act(); pending.RemoveAt(0); }
                Pin();
                if (now < Seconds) { rec.Frame(now); return; }

                tick.Stop();
                rec.Finish();
                CloseScene();
                SceneH = 720;
                MakeGif("backgrounds-demo", width: 800, fps: 12);
                MakePoster("backgrounds-demo", "screenshot-backgrounds.webp", at: 6.4);
                Console.WriteLine("Saved " + Path.Combine(_out, "backgrounds-demo.mp4") + " and .gif");
                then();
            };
            tick.Start();
        });
    }

    // ---------- Scene ----------

    internal static void CloseScene()
    {
        foreach (var w in _overlays) w.Close();
        foreach (var f in _fences) f.Close();
        _overlays.Clear();
        _fences.Clear();
        _scene?.Close();
        _scene = null;
    }

    internal static void ShowScene()
    {
        _caption = new TextBlock
        {
            Foreground = Brushes.White,
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Padding = new Thickness(18, 8, 18, 8)
        };
        var pill = new Border
        {
            Child = _caption,
            Background = new SolidColorBrush(Color.FromArgb(170, 10, 12, 20)),
            CornerRadius = new CornerRadius(20),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 28)
        };

        _pill = pill;

        // The website's backyard: grass and boards behind a fence make its transparency easy to see.
        var yard = Path.Combine(_work, "wallpaper.png");
        if (!File.Exists(yard)) Ffmpeg($"-y -i \"{FindRepoFile(Path.Combine("site", "yard", "wallpaper-day.webp"))}\" \"{yard}\"");
        var wallpaper = new Grid
        {
            Background = new ImageBrush(new BitmapImage(new Uri(yard))) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Bottom }
        };
        wallpaper.Children.Add(pill);

        _scene = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            Left = SceneX,
            Top = SceneY,
            Width = SceneW,
            Height = SceneH,
            Content = wallpaper
        };
        _scene.Show();
    }

    internal static FenceWindow AddFence(FenceModel m, double x, double y)
    {
        // A fence places itself where its model says once its window exists, so the model
        // carries the position (setting Left/Top alone gets overridden).
        m.Left = SceneX + x;
        m.Top = SceneY + y;
        var w = new FenceWindow(m) { ShowActivated = false, Topmost = true };
        w.Left = m.Left;
        w.Top = m.Top;
        w.Show();
        _fences.Add(w);
        return w;
    }

    // Fences put themselves in the desktop layer; keep them above the scene for the recording,
    // and search or Quick Look above them.
    internal static void Pin()
    {
        foreach (var w in _fences.Cast<Window>().Concat(_overlays).Where(w => w.IsVisible))
            SetWindowPos(new WindowInteropHelper(w).Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
    }

    /// <summary>Put a window (in screen pixels within the scene) on top of the fences.</summary>
    internal static void ShowOverlay(Window w, double x, double y, double width = double.NaN, double height = double.NaN)
    {
        w.Topmost = true;
        w.Show();
        // Windows that size themselves to the monitor (Quick Look) get the scene's size instead.
        if (!double.IsNaN(width)) w.Width = width;
        if (!double.IsNaN(height)) w.Height = height;
        w.Left = SceneX + x;
        w.Top = SceneY + y;
        _overlays.Add(w);
        Pin();
    }

    private static readonly MethodInfo ApplyBackground =
        typeof(FenceWindow).GetMethod("ApplyBackground", BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static readonly FieldInfo ModelField =
        typeof(FenceWindow).GetField("_model", BindingFlags.Instance | BindingFlags.NonPublic)!;

    internal static void Set(FenceWindow w, Action<FenceModel> change)
    {
        change((FenceModel)ModelField.GetValue(w)!);
        ApplyBackground.Invoke(w, null);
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

    internal static void Caption(string text) { if (_caption != null) _caption.Text = text; }

    // ---------- Demo content ----------

    private static (List<string> apps, List<string> photos, List<string> media) DemoItems()
    {
        var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var sys = Environment.SystemDirectory;
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        var apps = new List<string>();
        foreach (var (name, target) in new[]
                 {
                     ("Microsoft Edge", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe")),
                     ("File Explorer", Path.Combine(win, "explorer.exe")),
                     ("Notepad", Path.Combine(sys, "notepad.exe")),
                     ("Calculator", Path.Combine(sys, "calc.exe")),
                     ("Task Manager", Path.Combine(sys, "Taskmgr.exe")),
                 })
        {
            if (!File.Exists(target)) continue;
            var link = Path.Combine(_work, name + ".lnk");
            dynamic l = shell.CreateShortcut(link);
            l.TargetPath = target;
            l.Save();
            apps.Add(link);
        }

        List<string> Files(params string[] names) => names.Select(n =>
        {
            var p = Path.Combine(_work, n);
            File.WriteAllText(p, "");
            return p;
        }).ToList();

        return (apps,
                Files("Beach Trip.jpg", "Birthday.png", "Mountains.jpg", "Family.jpg", "Sunset.png"),
                Files("Vacation.mp4", "Playlist.m3u", "Podcast.mp3", "Trailer.mp4"));
    }

    // A simple summer landscape (sky, sun, layered hills) drawn here, so it's free to publish.
    internal static string DrawLandscape(string path)
    {
        const int w = 1600, h = 900;
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(
                new GradientStopCollection
                {
                    new(Color.FromRgb(0x6F, 0xA8, 0xC4), 0.0),
                    new(Color.FromRgb(0xB9, 0xD9, 0xE0), 0.45),
                    new(Color.FromRgb(0xF7, 0xE3, 0xA8), 0.8),
                    new(Color.FromRgb(0xF6, 0xC9, 0x6B), 1.0),
                }, 90), null, new Rect(0, 0, w, h));
            dc.DrawEllipse(new RadialGradientBrush(Color.FromRgb(0xFF, 0xF7, 0xC2), Color.FromArgb(0, 0xFF, 0xF0, 0xB0)),
                           null, new Point(w * 0.62, h * 0.66), 260, 260);

            var hills = new[] { (0.62, "#8DAE9B"), (0.72, "#5E8F62"), (0.82, "#3E7336"), (0.9, "#234A24") };
            var rnd = new Random(7);
            foreach (var (baseline, color) in hills)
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
        using (var fs = File.Create(path)) enc.Save(fs);
        return path;
    }

    // ---------- Recording ----------

    internal static Recording StartRecording(string name) => new(name);

    /// <summary>Draws the scene, its fences and what is over them into pictures, and pipes those to ffmpeg. Nothing is
    /// taken from the screen, so the windows may be covered or on a desktop nobody sees.</summary>
    internal sealed class Recording
    {
        private const int Fps = 30;
        private readonly Process _process;
        private readonly byte[] _pixels = new byte[SceneW * SceneH * 4];
        private int _written;

        public Recording(string name)
        {
            var mp4 = Path.Combine(_out, name + ".mp4");
            _process = Process.Start(new ProcessStartInfo(_ffmpeg,
                $"-y -hide_banner -loglevel error -f rawvideo -pix_fmt bgra -video_size {SceneW}x{SceneH} -framerate {Fps} -i - " +
                $"-c:v libx264 -preset slow -crf 24 -pix_fmt yuv420p -movflags +faststart \"{mp4}\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true })!;
        }

        /// <summary>The scene as it is at this time (seconds), as often as the clip's frame rate needs it.</summary>
        public void Frame(double now)
        {
            int due = (int)(now * Fps) + 1 - _written;
            if (due <= 0) return;
            DrawingVisual drawing = new(), caption = new();
            using (var dc = drawing.RenderOpen())
                foreach (var w in new[] { _scene! }.Concat(_fences).Concat(_overlays).Where(w => w.IsVisible))
                {
                    var root = (FrameworkElement)w.Content;
                    if (root.ActualWidth < 1 || root.ActualHeight < 1) continue;
                    var picture = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth), (int)Math.Ceiling(root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                    picture.Render(root);
                    dc.DrawImage(picture, new Rect(w.Left - SceneX, w.Top - SceneY, picture.PixelWidth, picture.PixelHeight));
                }
            // The caption again, over fences that reach down to it.
            if (_pill is { ActualWidth: > 0 })
                using (var dc = caption.RenderOpen())
                    dc.DrawRectangle(new VisualBrush(_pill), null, new Rect(_pill.TranslatePoint(new Point(0, 0), (UIElement)_scene!.Content), _pill.RenderSize));
            var frame = new RenderTargetBitmap(SceneW, SceneH, 96, 96, PixelFormats.Pbgra32);
            frame.Render(drawing);
            if (SceneH < 720) frame.Render(caption); // elsewhere the scene shows it already
            frame.CopyPixels(_pixels, SceneW * 4, 0);
            for (; due > 0; due--, _written++) _process.StandardInput.BaseStream.Write(_pixels, 0, _pixels.Length);
        }

        public void Finish()
        {
            _process.StandardInput.Close();
            _process.WaitForExit();
            if (_process.ExitCode != 0) throw new InvalidOperationException("ffmpeg couldn't write the clip");
        }
    }

    // README-friendly GIF with a palette made for the clip.
    internal static void MakeGif(string name, int width, int fps)
    {
        var mp4 = Path.Combine(_out, name + ".mp4");
        var gif = Path.Combine(_out, name + ".gif");
        Ffmpeg($"-y -i \"{mp4}\" -vf \"fps={fps},scale={width}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle\" \"{gif}\"");
    }

    // The picture the website shows until the clip is played: one of its frames.
    internal static void MakePoster(string name, string file, double at) =>
        Ffmpeg(FormattableString.Invariant($"-y -ss {at} -i \"{Path.Combine(_out, name + ".mp4")}\" -frames:v 1 -c:v libwebp -quality 86 \"{Path.Combine(_out, file)}\""));

    internal static void Ffmpeg(string args)
    {
        using var p = Process.Start(new ProcessStartInfo(_ffmpeg, "-hide_banner -loglevel error " + args)
        { UseShellExecute = false, CreateNoWindow = true })!;
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException("ffmpeg failed: " + args);
    }

    internal static void After(double seconds, Action action)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        t.Tick += (_, __) => { t.Stop(); action(); };
        t.Start();
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
