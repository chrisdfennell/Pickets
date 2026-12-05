using System;
using System.Threading;
using System.Windows;
using Pickets.Services;

namespace Pickets
{
    public partial class UpdateDialog : Window
    {
        internal enum Result { Later, Skip, ReadyToInstall, OpenedReleasePage }

        private readonly UpdateInfo _update;
        private readonly bool _canInstall;
        private CancellationTokenSource? _download;

        internal Result Choice { get; private set; } = Result.Later;

        /// <summary>Path of the verified MSI when Choice is ReadyToInstall.</summary>
        internal string? MsiPath { get; private set; }

        internal UpdateDialog(UpdateInfo update)
        {
            InitializeComponent();
            _update = update;

            // The portable zip can't be upgraded by the installer; send those users to the
            // release page instead.
            _canInstall = UpdateService.IsInstalledCopy && update.MsiUrl != null;

            TitleText.Text = $"Pickets {update.Version.ToString(3)} is available";
            SubtitleText.Text = Subtitle(UpdateService.CurrentVersion, UpdateService.IsInstalledCopy,
                                         update.MsiUrl != null, UpdateService.Kind == InstallKind.AllUsers);
            NotesBox.Text = string.IsNullOrWhiteSpace(update.Notes) ? "No release notes." : update.Notes.Trim();
            InstallButton.Content = _canInstall ? "Install now" : "Open download page";

            Closing += (_, __) => _download?.Cancel();
        }

        /// <summary>What the window says under its title (UPD-011, UPD-012, UPD-015).</summary>
        internal static string Subtitle(Version current, bool installedCopy, bool hasInstaller, bool forEveryone)
        {
            string have = $"You have {current.ToString(3)}. ";
            if (installedCopy && hasInstaller)
                return have + "Installing closes Pickets, updates it" +
                       (forEveryone ? " (Windows will ask for permission)" : "") +
                       ", and starts it again. Your fences are kept.";
            if (installedCopy)
                return have + "This release has no installer for this copy, so download the new version from the release page.";
            return have + "This copy wasn't installed with the installer, so download the new version from the release page.";
        }

        /// <summary>What the window says when the download ended without the installer, or null when
        /// there is nothing to say (UPD-022, UPD-026).</summary>
        internal static string? DownloadFailureText(Exception ex, bool closedByUser) =>
            closedByUser ? null : "The update couldn't be downloaded: " + ex.Message;

        private async void Install_Click(object sender, RoutedEventArgs e)
        {
            if (!_canInstall)
            {
                UpdateService.OpenReleasePage(_update);
                Choice = Result.OpenedReleasePage;
                Close();
                return;
            }

            InstallButton.IsEnabled = SkipButton.IsEnabled = false;
            Progress.Visibility = StatusText.Visibility = Visibility.Visible;
            StatusText.Text = "Downloading update…";
            _download = new CancellationTokenSource();

            try
            {
                var progress = new Progress<double>(p => Progress.Value = p);
                MsiPath = await UpdateService.DownloadAsync(_update, progress, _download.Token);
                Choice = Result.ReadyToInstall;
                Close();
            }
            catch (Exception ex)
            {
                // Only the window closing mid-download ("Later") is quiet; a request that timed out is
                // a failure too, even though .NET reports it as canceled (UPD-026).
                if (DownloadFailureText(ex, _download.IsCancellationRequested) is not string failure) return;
                (System.Windows.Application.Current as App)?.SafeLog("Update download", ex);
                StatusText.Text = failure;
                Progress.Visibility = Visibility.Collapsed;
                InstallButton.IsEnabled = SkipButton.IsEnabled = true;
            }
        }

        private void Skip_Click(object sender, RoutedEventArgs e)
        {
            Choice = Result.Skip;
            Close();
        }

        private void Later_Click(object sender, RoutedEventArgs e)
        {
            Choice = Result.Later;
            Close();
        }
    }
}
