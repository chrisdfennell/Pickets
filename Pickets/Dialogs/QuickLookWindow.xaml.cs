using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using WinForms = System.Windows.Forms;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Pickets.Services;

namespace Pickets
{
    /// <summary>
    /// Large preview of a fence item (Space on a tile): pictures, video/audio with sound, text
    /// and code, or a big icon with file details. ←/→ step through the fence's items, Enter
    /// opens, Space or Esc closes.
    /// </summary>
    public partial class QuickLookWindow : Window
    {
        private static readonly string[] PictureExt = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff", ".ico", ".heic", ".heif" };
        private static readonly string[] VideoExt = { ".mp4", ".m4v", ".mov", ".wmv", ".avi", ".mkv", ".webm" };
        private static readonly string[] AudioExt = { ".mp3", ".wav", ".wma", ".m4a", ".aac", ".flac", ".ogg" };
        private static readonly string[] TextExt =
        {
            ".txt", ".md", ".log", ".csv", ".json", ".xml", ".yml", ".yaml", ".ini", ".cfg", ".conf", ".toml",
            ".cs", ".js", ".ts", ".py", ".ps1", ".bat", ".cmd", ".sh", ".html", ".htm", ".css", ".sql", ".c", ".cpp", ".h", ".java", ".go", ".rs"
        };
        private const int MaxTextBytes = 256 * 1024;

        private readonly IReadOnlyList<FenceItem> _items;
        private int _index;
        private bool _playing;

        public QuickLookWindow(IReadOnlyList<FenceItem> items, int index)
        {
            InitializeComponent();
            _items = items;
            _index = Math.Clamp(index, 0, Math.Max(0, items.Count - 1));

            PlaceOnCursorMonitor();
            PreviewKeyDown += QuickLook_PreviewKeyDown;
            Closed += (_, __) => StopMedia();
            Loaded += (_, __) => { Activate(); Focus(); };
            ShowItem();
        }

        // About two-thirds of the monitor the mouse is on, centered.
        private void PlaceOnCursorMonitor()
        {
            var area = Pickets.Services.ScreenLayout.WorkAreaAtCursor();
            double w = Math.Min(1200, area.Width * 0.7), h = Math.Min(860, area.Height * 0.78);
            DesktopHelper.PlaceWindow(this, new Rect(area.Left + (area.Width - w) / 2, area.Top + (area.Height - h) / 2, w, h));
        }

        private void ShowItem()
        {
            StopMedia();
            foreach (var v in new UIElement[] { PictureView, MediaView, TextView, InfoView }) v.Visibility = Visibility.Collapsed;
            PrevButton.IsEnabled = _index > 0;
            NextButton.IsEnabled = _index < _items.Count - 1;
            if (_items.Count == 0) return;

            var item = _items[_index];
            var path = item.Path;
            NameText.Text = item.DisplayName;
            HeaderIcon.Source = item.Icon;
            DetailsText.Text = Details(path);

            var ext = Path.GetExtension(path).ToLowerInvariant();
            try
            {
                if (File.Exists(path) && PictureExt.Contains(ext) && ShowPicture(path)) return;
                if (File.Exists(path) && (VideoExt.Contains(ext) || AudioExt.Contains(ext)))
                {
                    ShowMedia(path, audioOnly: AudioExt.Contains(ext));
                    return;
                }
                if (File.Exists(path) && TextExt.Contains(ext) && ShowText(path)) return;
            }
            catch (Exception ex)
            {
                (System.Windows.Application.Current as App)?.SafeLog("Quick Look", ex);
            }
            ShowInfo(item);
        }

        private bool ShowPicture(string path)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(path);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth = 2400; // plenty for a preview, bounded memory
            bmp.EndInit();
            bmp.Freeze();
            PictureView.Source = bmp;
            PictureView.Visibility = Visibility.Visible;
            return true;
        }

        private void ShowMedia(string path, bool audioOnly)
        {
            MediaView.Visibility = Visibility.Visible;
            AudioGlyph.Visibility = audioOnly ? Visibility.Visible : Visibility.Collapsed;
            Player.Source = new Uri(path);
            Player.Play();
            _playing = true;
            PlayPause.Content = ""; // pause glyph
        }

        private bool ShowText(string path)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var buffer = new byte[Math.Min(fs.Length, MaxTextBytes)];
            int read = fs.Read(buffer, 0, buffer.Length);
            if (buffer.Take(read).Contains((byte)0)) return false; // binary after all

            var text = Encoding.UTF8.GetString(buffer, 0, read);
            if (fs.Length > MaxTextBytes) text += Loc.Get("Preview_PreviewShowsTheFirst256KB");
            TextView.Text = text;
            TextView.Visibility = Visibility.Visible;
            TextView.ScrollToHome();
            return true;
        }

        // Anything else: the biggest icon/thumbnail Windows has, plus details.
        private void ShowInfo(FenceItem item)
        {
            InfoImage.Source = item.Icon; // until the big one is there
            Pickets.Services.IconLoader.Shared.Load(this, new[] { item }, i =>
            {
                var large = Pickets.Services.ShellThumbnail.GetLarge(i.Path, 256);
                if (large != null)
                    Dispatcher.BeginInvoke(() => { if (_items.Count > _index && ReferenceEquals(_items[_index], i)) InfoImage.Source = large; });
            });
            InfoText.Text = item.Path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)
                ? Loc.Get("Preview_PressEnterToOpenIt")
                : Loc.Get("Preview_NoPreviewForThisKindOf");
            InfoView.Visibility = Visibility.Visible;
        }

        internal static string Details(string path)
        {
            try
            {
                if (path.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) return Loc.Get("Preview_WindowsItem");
                if (Directory.Exists(path))
                {
                    var d = new DirectoryInfo(path);
                    return Loc.Format("Preview_FolderModified", d.LastWriteTime, d.Parent?.FullName);
                }
                var f = new FileInfo(path);
                return Loc.Format("Preview_Modified", TypeName(f.Extension), Size(f.Length), f.LastWriteTime, f.DirectoryName);
            }
            catch { return path; }
        }

        private static string TypeName(string ext) =>
            string.IsNullOrEmpty(ext) ? Loc.Get("Preview_FileLabel") : Loc.Format("Preview_File", ext.TrimStart('.').ToUpperInvariant());

        // Sizes read the same as in list view and the tooltip (ITEM-122, FIND-022).
        private static string Size(long bytes) => Pickets.Services.ItemDetails.Size(bytes);

        // ---------- Media ----------
        private void Player_MediaOpened(object sender, RoutedEventArgs e) { }

        private void Player_MediaEnded(object sender, RoutedEventArgs e)
        {
            Player.Position = TimeSpan.Zero;
            Player.Play();
        }

        private void PlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (_playing) Player.Pause(); else Player.Play();
            _playing = !_playing;
            PlayPause.Content = _playing ? "" : ""; // pause / play glyphs
        }

        private void StopMedia()
        {
            try { Player.Stop(); Player.Source = null; } catch { /* ignore */ }
            _playing = false;
        }

        // ---------- Navigation ----------
        private void Step(int delta)
        {
            int next = _index + delta;
            if (next < 0 || next >= _items.Count) return;
            _index = next;
            ShowItem();
        }

        private void QuickLook_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Escape:
                case Key.Space:
                    Close(); e.Handled = true; break;
                case Key.Left:
                case Key.Up:
                    Step(-1); e.Handled = true; break;
                case Key.Right:
                case Key.Down:
                    Step(+1); e.Handled = true; break;
                case Key.Enter:
                    Open_Click(this, new RoutedEventArgs()); e.Handled = true; break;
            }
        }

        private void Prev_Click(object sender, RoutedEventArgs e) => Step(-1);
        private void Next_Click(object sender, RoutedEventArgs e) => Step(+1);
        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            if (_items.Count == 0) return;
            var path = _items[_index].Path;
            Close();
            FenceWindow.LaunchPath(path);
        }
    }
}
