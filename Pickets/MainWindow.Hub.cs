using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Pickets.Services;

using MessageBox = Pickets.ThemedMessageBox;
using Button = System.Windows.Controls.Button;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Brushes = System.Windows.Media.Brushes;
using TextBox = System.Windows.Controls.TextBox;

namespace Pickets
{
    // The main window's pages: Home (fence list + quick actions), Settings and About.
    public partial class MainWindow
    {
        /// <summary>One row in the Home page's fence list.</summary>
        public sealed class FenceRow
        {
            public FenceRow(FenceWindow window) => Window = window;
            public FenceWindow Window { get; }
            public string Name { get; init; } = "";
            public string Details { get; init; } = "";
            public Brush Swatch { get; init; } = Brushes.Gray;
            public string State { get; init; } = "";
            public Brush StateBrush { get; init; } = Brushes.Transparent;
            public string ShowLabel { get; init; } = "";
        }

        /// <summary>One saved layout on the Settings page.</summary>
        public sealed class LayoutRow
        {
            public string Title { get; init; } = "";
            public string Details { get; init; } = "";
            public object? Snapshot { get; init; }
        }

        private void InitHub()
        {
            // The switch shows the real state (the registry), even if config disagrees.
            _config.Options.RunAtStartup = _config.Options.RunAtStartup || StartupHelper.IsRunAtStartupEnabled();
            _config.Options.StartSilently ??= _firstRun || !_config.Options.RunAtStartup;
            _startupSwitchShown = _config.Options.RunAtStartup;
            SettingsPage.DataContext = _config.Options;

            var version = Loc.Format("App_Version", UpdateService.CurrentVersion.ToString(3)) + (Sandbox.IsActive ? Loc.Get("Hub_Sandbox") : "");
            SidebarVersion.Text = version;
            VersionText.Text = version;
            AboutVersion.Text = version;

            StateChanged += (_, __) =>
            {
                _lastShownState = ShownState(WindowState, _lastShownState); // APP-010, APP-071
                ApplyWindowStateLook();
            };

            RestoreWindowPlacement();
            _lastShownState = ShownState(WindowState, WindowState.Normal);
            ApplyWindowStateLook(); // StateChanged doesn't run for the state it opens in (APP-002)
            Closing += (_, __) => RememberWindowPlacement();

            PreviewKeyDown += (_, e) =>
            {
                if (e.Key != Key.F1) return;
                ShowKeyboardHelp();
                e.Handled = true;
            };
            FenceWindow.RequestKeyboardHelp = ShowKeyboardHelp;

            InitMonitorSettings();
            RefreshSettingsPage();
            RefreshHome();

            // Screen readers: name icon buttons and the switches in Settings (Services/Accessibility).
            Pickets.Services.Accessibility.NameControls(this, (Style)FindResource("Hub.SettingRow"));
        }

        // ---------- Window placement ----------
        // Reopen where it was (if that's still on a screen), at the same size and page.
        private void RestoreWindowPlacement()
        {
            var o = _config.Options;
            if (!PlaceAsSaved(this, o)) WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (o.MainMaximized) WindowState = WindowState.Maximized;

            switch (o.MainPage)
            {
                case "Settings": NavSettings.IsChecked = true; break;
                case "About": NavAbout.IsChecked = true; break;
            }
        }

        /// <summary>Puts a window at the saved place, or on the nearest screen when that place is gone
        /// (APP-011, APP-012). False when no place is saved.</summary>
        private static bool PlaceAsSaved(Window window, AppOptions o)
        {
            if (o.MainWidth is not double w || o.MainHeight is not double h || o.MainLeft is not double l || o.MainTop is not double t)
                return false;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            DesktopHelper.PlaceWindow(window, ScreenLayout.FitOnScreen(
                new Rect(l, t, Math.Max(window.MinWidth, w), Math.Max(window.MinHeight, h))));
            return true;
        }

        /// <summary>Shows a window. One that was never open got its place at a silent sign-in, maybe hours
        /// ago: it is placed again, on the screens there are now (APP-013).</summary>
        internal static void ShowOnScreen(Window window, AppOptions o)
        {
            if (!window.IsLoaded) PlaceAsSaved(window, o);
            window.Show();
        }

        // The window's state the last time it wasn't minimized: hidden in the tray it is minimized,
        // but it still counts as maximized or not (APP-010, APP-071).
        private WindowState _lastShownState = WindowState.Normal;

        /// <summary>The state the window counts as being in: while minimized (hidden in the tray) the
        /// one it had before, otherwise the one it has (APP-010, APP-071).</summary>
        internal static WindowState ShownState(WindowState now, WindowState lastShown) =>
            now == WindowState.Minimized ? lastShown : now;

        private void RememberWindowPlacement()
        {
            if (!IsLoaded) return; // Quit from the tray before the first Show: keep the saved placement.
            var o = _config.Options;
            var r = RestoreBounds.IsEmpty ? new Rect(Left, Top, Width, Height) : RestoreBounds;
            o.MainLeft = r.Left; o.MainTop = r.Top; o.MainWidth = r.Width; o.MainHeight = r.Height;
            o.MainMaximized = ShownState(WindowState, _lastShownState) == WindowState.Maximized; // also from the tray (APP-010)
            o.MainPage = NavSettings.IsChecked == true ? "Settings" : NavAbout.IsChecked == true ? "About" : "Home";
        }

        // ---------- Window buttons ----------
        private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized; // → tray
        private void MaximizeButton_Click(object sender, RoutedEventArgs e) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        // The X asks; tray Exit and Alt+F4 still quit straight away.
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var choice = MessageBox.Show(this,
                Loc.Get("Hub_MinimizePicketsToTheTrayOr"),
                Loc.Get("Hub_ClosePickets"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Yes,
                new Dictionary<MessageBoxResult, string>
                {
                    [MessageBoxResult.Yes] = Loc.Get("Hub_MinimizeToTray"),
                    [MessageBoxResult.No] = Loc.Get("Tray_Exit"),
                });
            if (choice == MessageBoxResult.Yes) WindowState = WindowState.Minimized; // → tray
            else if (choice == MessageBoxResult.No) Close();
        }

        // ---------- Navigation ----------
        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (HomePage == null) return; // during InitializeComponent
            var page = (sender as FrameworkElement)?.Tag as string;
            HomePage.Visibility = page == "Home" ? Visibility.Visible : Visibility.Collapsed;
            SettingsPage.Visibility = page == "Settings" ? Visibility.Visible : Visibility.Collapsed;
            AboutPage.Visibility = page == "About" ? Visibility.Visible : Visibility.Collapsed;
            PageScroller.ScrollToTop();

            if (page == "Home") RefreshHome();
            if (page == "Settings") RefreshSettingsPage();
        }

        // F1 (here or in a fence), or About → Keyboard shortcuts. One window, brought back if open.
        private KeyboardHelpWindow? _keyboardHelp;

        private void ShowKeyboardHelp()
        {
            if (_keyboardHelp != null) { _keyboardHelp.Activate(); return; }
            _keyboardHelp = new KeyboardHelpWindow(_config.Options);
            _keyboardHelp.Closed += (_, __) => _keyboardHelp = null;
            _keyboardHelp.Show();
            _keyboardHelp.Activate();
        }

        private void KeyboardHelp_Click(object sender, RoutedEventArgs e) => ShowKeyboardHelp();

        // About → Copy diagnostics: a redacted summary to paste into a bug report.
        private void CopyDiagnostics_Click(object sender, RoutedEventArgs e)
        {
            var log = (System.Windows.Application.Current as App)?.LogPath ?? "";
            try
            {
                System.Windows.Clipboard.SetText(Diagnostics.Build(_config, log));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.Get("Hub_TheDiagnosticsCouldntBeCopied") + ex.Message, "Pickets",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            MessageBox.Show(this, Loc.Get("Hub_DiagnosticsCopiedPasteThemIntoYour"),
                            "Pickets", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Link_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not string url) return;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { /* ignore */ }
        }

        // ---------- Home ----------
        private bool _homeRefreshQueued;

        // Many changes save the config; refresh the list once things settle.
        private void QueueHomeRefresh()
        {
            if (_homeRefreshQueued || FenceList == null) return;
            _homeRefreshQueued = true;
            Dispatcher.BeginInvoke(() => { _homeRefreshQueued = false; RefreshHome(); },
                                   System.Windows.Threading.DispatcherPriority.Background);
        }

        private void RefreshHome()
        {
            if (FenceList == null) return;

            // From the current palette (light or dark); the list is rebuilt when the theme changes.
            var defaultSwatch = (Brush)FindResource("Hub.Swatch");
            var shownBrush = (Brush)FindResource("Hub.StateShown");
            var closedBrush = (Brush)FindResource("Hub.StateClosed");
            var rolledBrush = (Brush)FindResource("Hub.StateRolled");

            var rows = _openWindows
                .OrderBy(w => w.IsClosedByUser)
                .ThenBy(w => w.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .Select(w =>
                {
                    string state; Brush stateBrush;
                    if (w.IsClosedByUser) { state = Loc.Get("Hub_ClosedLabel"); stateBrush = closedBrush; }
                    else if (_peeked) { state = Loc.Get("Hub_Hidden"); stateBrush = closedBrush; }
                    else if (w.IsCollapsed) { state = Loc.Get("Hub_RolledUp"); stateBrush = rolledBrush; }
                    else { state = Loc.Get("Hub_Shown"); stateBrush = shownBrush; }

                    Brush swatch = defaultSwatch;
                    if (!string.IsNullOrEmpty(w.AccentColor))
                    {
                        try { swatch = (Brush)new BrushConverter().ConvertFromString(w.AccentColor)!; } catch { /* keep default */ }
                    }

                    int n = w.ItemCount;
                    string items = n == 1 ? Loc.Get("Count_OneItem") : Loc.Format("Count_Items", n);
                    return new FenceRow(w)
                    {
                        Name = w.DisplayName,
                        Details = w.IsPortal ? Loc.Format("Hub_FolderPortal", items, w.FolderPath)
                                : w.IsMonitor ? Loc.Get("Hub_SystemMonitor") + w.MonitorSummary
                                : w.TabCount > 0 ? Loc.Format("Hub_Tabs", items, w.TabCount) : items,
                        Swatch = swatch,
                        State = state,
                        StateBrush = stateBrush,
                        ShowLabel = w.IsClosedByUser ? Loc.Get("Preview_Open") : Loc.Get("Command_Close")
                    };
                })
                .ToList();
            FenceList.ItemsSource = rows;

            int fences = rows.Count;
            int totalItems = RealFences.Sum(w => w.ItemCount);
            int closed = _openWindows.Count(w => w.IsClosedByUser);
            SummaryText.Text = (fences == 1 ? Loc.Get("Count_OneFence") : Loc.Format("Count_Fences", fences)) +
                               Loc.Format("Hub_DesktopItems", totalItems) +
                               (closed > 0 ? Loc.Format("Hub_Closed", closed) : "");

            ToggleAllButton.Content = _peeked ? Loc.Get("Hub_ShowAllFences") : Loc.Get("Welcome_HideAllFences");
            RefreshProfileButton();
            SearchTileHint.Text = _config.Options.GlobalHotkeys
                ? Loc.Format("Hub_FindAnyItem", HotkeyText.NoBreak(_config.Options.SearchHotkey))
                : Loc.Get("Hub_FindAnyItemInAnyFence");
            Pickets.Services.Accessibility.NameFromWords(SearchTile); // its name follows the hint (A11Y-036)
        }

        private void ToggleAllFences_Click(object sender, RoutedEventArgs e)
        {
            TogglePeek();
            RefreshHome();
        }

        private static FenceWindow? RowWindow(object sender) => ((sender as FrameworkElement)?.Tag as FenceRow)?.Window;

        private void FenceRow_ShowClose_Click(object sender, RoutedEventArgs e)
        {
            if (RowWindow(sender) is not { } w) return;
            if (w.IsClosedByUser) w.Reopen();
            else w.CloseFence();
            SaveConfig();
        }

        private void FenceRow_Locate_Click(object sender, RoutedEventArgs e)
        {
            if (RowWindow(sender) is not { } w) return;
            if (w.IsClosedByUser) { w.Reopen(); SaveConfig(); }
            w.Locate();
        }

        private void FenceRow_Delete_Click(object sender, RoutedEventArgs e)
        {
            RowWindow(sender)?.RequestDelete();
            RefreshHome();
        }

        // ---------- Settings ----------
        private bool _lastShowThumbnails, _lastHideExtensions;

        private void RefreshSettingsPage()
        {
            if (SettingsPage == null) return;
            // Re-bind so every switch shows the current values.
            SettingsPage.DataContext = null;
            SettingsPage.DataContext = _config.Options;
            _lastShowThumbnails = _config.Options.ShowThumbnails;
            _lastHideExtensions = _config.Options.HideFileExtensions;

            SearchHotkeyBox.Text = _config.Options.SearchHotkey;
            ToggleHotkeyBox.Text = _config.Options.ToggleFencesHotkey;
            FrontHotkeyBox.Text = _config.Options.FrontHotkey;
            ProfileHotkeyBox.Text = _config.Options.ProfileHotkey;
            RefreshLanguageButton();
            ThemeButton.Content = ThemeLabel(_config.Options.Theme) + "  ▾";
            UpdateHotkeyStatus();
            RefreshLayouts();
            RefreshMonitorSettings();
        }

        private void RefreshLanguageButton()
        {
            var name = Loc.LanguageName(_config.Options.Language);
            LanguageButton.Content = name + "  ▾";
            System.Windows.Automation.AutomationProperties.SetName(LanguageButton, Loc.Format("Language_Choice", name));
        }

        private void LanguageButton_Click(object sender, RoutedEventArgs e) =>
            ShowChoices(LanguageButton, Loc.Languages, _config.Options.Language, Loc.LanguageName, language =>
            {
                _config.Options.Language = language;
                RefreshLanguageButton();
                SaveConfig();
            });

        private static string ThemeLabel(AppTheme theme) =>
            Loc.Get("Theme_" + (Enum.IsDefined(theme) ? theme : AppTheme.System));

        private void ThemeButton_Click(object sender, RoutedEventArgs e) =>
            ShowChoices(ThemeButton, Enum.GetValues<AppTheme>(), _config.Options.Theme, ThemeLabel, theme =>
            {
                _config.Options.Theme = theme;
                Theme.Apply(theme);
                ThemeButton.Content = ThemeLabel(theme) + "  ▾";
                SaveConfig();
            });

        // Every switch on the Settings page: the binding has already updated the option.
        /// <summary>The caption button and margin for the window's state: Restore while maximized,
        /// with the content kept inside the screen (APP-002).</summary>
        private void ApplyWindowStateLook()
        {
            // Maximized borderless windows overhang the screen slightly; keep content inside.
            if (Content is FrameworkElement root)
                root.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            MaxButton.Content = WindowState == WindowState.Maximized ? "" : "";
            MaxButton.ToolTip = WindowState == WindowState.Maximized ? Loc.Get("Command_Restore") : Loc.Get("Hub_Maximize");
        }

        // What the Start with Windows switch showed before the last Settings change (CFG-042).
        private bool _startupSwitchShown;

        private void Setting_Changed(object sender, RoutedEventArgs e)
        {
            var o = _config.Options;

            // Only the Start with Windows switch itself touches the entry (CFG-042).
            if (StartupHelper.SwitchChangesEntry(_startupSwitchShown, o.RunAtStartup))
                StartupHelper.SetRunAtStartup(o.RunAtStartup);
            _startupSwitchShown = o.RunAtStartup;
            if (!o.DoubleClickPeekFences && _peeked) SetFencesHidden(false); // un-peek when turning it off
            ApplyDoubleClickSetting();
            ApplyHotkeySetting();
            UpdateHotkeyStatus();

            if (o.ShowThumbnails != _lastShowThumbnails || o.HideFileExtensions != _lastHideExtensions)
            {
                _lastShowThumbnails = o.ShowThumbnails;
                _lastHideExtensions = o.HideFileExtensions;
                foreach (var w in _openWindows) w.RefreshItems();
            }
            SystemMonitor.PublicIpEnabled = o.MonitorPublicIp;
            ApplyMonitorOptionsToAll(); // units, warning colors, public IP

            SaveConfig();
        }

        private void UpdateHotkeyStatus()
        {
            bool problem = _config.Options.GlobalHotkeys && _hotkeyProblems.Count > 0;
            HotkeyStatus.Text = string.Join("  ", _hotkeyProblems) + (problem ? Loc.Get("Hub_PickADifferentShortcut") : "");
            HotkeyStatus.Visibility = problem ? Visibility.Visible : Visibility.Collapsed;
            SearchHotkeyBox.IsEnabled = ToggleHotkeyBox.IsEnabled = FrontHotkeyBox.IsEnabled =
                ProfileHotkeyBox.IsEnabled = _config.Options.GlobalHotkeys;
        }

        // Which option a shortcut box edits (its Tag).
        private string HotkeyFor(TextBox box) => box.Tag switch
        {
            "Search" => _config.Options.SearchHotkey,
            "Front" => _config.Options.FrontHotkey,
            "Profile" => _config.Options.ProfileHotkey,
            _ => _config.Options.ToggleFencesHotkey,
        };

        // ---- Shortcut recorder: click the box, press the new combination (Esc cancels) ----
        private void HotkeyBox_GotFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is TextBox box) box.Text = Loc.Get("Hub_PressAShortcut");
            // Windows would hand Pickets' own shortcuts to Pickets instead of the box (KEY-025).
            _hotkeys?.Suspend();
        }

        private void HotkeyBox_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            _hotkeys?.Resume(); // KEY-025
            if (sender is not TextBox box) return;
            box.Text = HotkeyFor(box);
        }

        private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox box) return;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (HotkeyText.MovesFocus(Keyboard.Modifiers, key)) return; // Tab, Shift+Tab: no keyboard trap (KEY-026)
            e.Handled = true;

            if (key == Key.Escape) { Keyboard.ClearFocus(); return; }

            var text = HotkeyText.Format(Keyboard.Modifiers, key);
            if (text == null) return; // still holding modifiers, or no modifier yet

            switch (box.Tag)
            {
                case "Search": _config.Options.SearchHotkey = text; break;
                case "Front": _config.Options.FrontHotkey = text; break;
                case "Profile": _config.Options.ProfileHotkey = text; break;
                default: _config.Options.ToggleFencesHotkey = text; break;
            }

            ApplyHotkeySetting();
            UpdateHotkeyStatus();
            SaveConfig();
            Keyboard.ClearFocus(); // shows the saved shortcut
        }

        // ---- Layouts ----
        private void RefreshLayouts()
        {
            var rows = LayoutSnapshots.List().Select(s => new LayoutRow
            {
                Title = s.Name,
                Details = (s.Automatic ? Loc.Get("Layout_Automatic") : "") +
                          Loc.Format("Layout_Details", s.Created, LayoutSnapshots.FenceCount(s.Fences.Count)),
                Snapshot = s
            }).ToList();
            LayoutList.ItemsSource = rows;
            NoLayoutsText.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SaveLayout_Click(object sender, RoutedEventArgs e)
        {
            SaveLayoutSnapshot();
            RefreshLayouts();
        }

        private void LayoutRestore_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is LayoutSnapshots.Snapshot snap)
            {
                RestoreLayoutSnapshot(snap);
                RefreshLayouts();
            }
        }

        private void LayoutDelete_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not LayoutSnapshots.Snapshot snap) return;
            if (MessageBox.Show(Loc.Format("Hub_DeleteTheSavedLayout", snap.Name), Loc.Get("Settings_Layouts"),
                                MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
            LayoutSnapshots.Delete(snap);
            RefreshLayouts();
        }

        private void ExportLayout_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = Loc.Get("Hub_ExportYourPicketsLayout"),
                FileName = Loc.Format("Hub_PicketsLayout", DateTime.Now),
                DefaultExt = ".json",
                Filter = Loc.Get("Hub_PicketsLayoutJson")
            };
            if (dlg.ShowDialog(this) != true) return;
            try { LayoutSnapshots.Export(dlg.FileName, _fences, _config.Rules); }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.Get("Hub_TheLayoutCouldntBeExported") + ex.Message, "Pickets",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ImportLayout_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = Loc.Get("Hub_ImportAPicketsLayout"),
                Filter = Loc.Get("Hub_PicketsLayoutJsonAllFiles")
            };
            if (dlg.ShowDialog(this) != true) return;

            LayoutSnapshots.Snapshot snap;
            try { snap = LayoutSnapshots.Import(dlg.FileName); }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.Get("Hub_ThatFileCouldntBeImported") + ex.Message, "Pickets",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (snap.NetworkFolders.Count > 0)
            {
                var keep = MessageBox.Show(
                    Loc.Format("Hub_KeepNetworkPortals",
                        string.Join("\n", snap.NetworkFolders.Distinct(StringComparer.OrdinalIgnoreCase).Take(8))),
                    Loc.Get("Hub_ImportLayout"), MessageBoxButton.YesNoCancel, MessageBoxImage.Warning, MessageBoxResult.No);
                if (keep == MessageBoxResult.Cancel) return;
                if (keep == MessageBoxResult.No) LayoutSnapshots.RemoveNetworkPortals(snap);
            }
            RestoreLayoutSnapshot(snap);
            RefreshLayouts();
        }

        private void OpenLayoutsFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(LayoutSnapshots.Folder);
                Process.Start(new ProcessStartInfo { FileName = LayoutSnapshots.Folder, UseShellExecute = true });
            }
            catch { /* ignore */ }
        }
    }
}
