using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Pickets.Services;

namespace Pickets
{
    // Fully-qualify to avoid WinForms ambiguity if present
    public partial class App : System.Windows.Application
    {
        // A sandbox (Services/Sandbox) gets its own names, so it runs next to the real Pickets.
        private static readonly string InstanceMutexName = @"Local\Pickets.SingleInstance" + Pickets.Services.Sandbox.InstanceSuffix;
        private static readonly string ShowEventName = @"Local\Pickets.ShowMainWindow" + Pickets.Services.Sandbox.InstanceSuffix;
        // A later launch asks (Ping) and the running Pickets answers (Pong) from its UI thread.
        private static readonly string PingEventName = @"Local\Pickets.Ping" + Pickets.Services.Sandbox.InstanceSuffix;
        private static readonly string PongEventName = @"Local\Pickets.Pong" + Pickets.Services.Sandbox.InstanceSuffix;

        private readonly string _logPath = Path.Combine(Pickets.Services.Sandbox.DataDir, "error.log");

        // Held for the app's lifetime so a second launch can tell we're running.
        private readonly Mutex _instanceMutex;
        private readonly bool _isPrimaryInstance;
        private EventWaitHandle? _showEvent, _pingEvent, _pongEvent;

        public App()
        {
            _instanceMutex = new Mutex(initiallyOwned: true, InstanceMutexName, out _isPrimaryInstance);

            // A second copy only signals the first one and exits (see OnStartup). It must not
            // register the icon-restore handler below, or exiting would un-hide the desktop
            // icons that the running instance deliberately hid.
            if (!_isPrimaryInstance || RestoreIconsOnly) return;

            // First start after the rename from OpenFences: bring the old settings along.
            if (!Pickets.Services.Sandbox.IsActive) Pickets.Services.LegacyMigration.Run();

            this.DispatcherUnhandledException += (s, e) =>
            {
                SafeLog("DispatcherUnhandledException", e.Exception);
                System.Windows.MessageBox.Show(Loc.Get("Startup_UnexpectedErrorUIThreadDetailsWere") + e.Exception.Message,
                    "Pickets", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                e.Handled = true; // keep app alive
            };

            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                SafeLog("AppDomain.UnhandledException", e.ExceptionObject as Exception);
            };

            // Safety net: restore desktop icons on ANY CLR shutdown path (clean exit,
            // unhandled crash, Environment.Exit) — not just MainWindow.OnClosed. It's
            // idempotent, so double-calling is harmless. (A hard TerminateProcess/kill can't run
            // managed code: then Explorer shows them again at the next sign-in, see DesktopIcons.)
            AppDomain.CurrentDomain.ProcessExit += (_, __) =>
            {
                try { DesktopHelper.RestoreDesktopIconsOnExit(); } catch { /* ignore */ }
            };

            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                SafeLog("TaskScheduler.UnobservedTaskException", e.Exception);
                e.SetObserved();
            };
        }

        /// <summary>"Pickets.exe --restore-icons" (or --show-icons): just bring the desktop icons back and
        /// quit, for when Pickets crashed (or won't start) and left them hidden. Also in the Start menu.</summary>
        private static bool RestoreIconsOnly => Environment.GetCommandLineArgs().Skip(1).Any(IsRestoreIcons);

        internal static bool IsRestoreIcons(string argument) => argument.ToLowerInvariant() is
            "--restore-icons" or "/restore-icons" or "--show-icons" or "/show-icons";

        private void RestoreIconsAndQuit()
        {
            string message;
            var icon = System.Windows.MessageBoxImage.Information;
            bool stuck = !_isPrimaryInstance && !RunningInstanceAnswers();
            if (!_isPrimaryInstance && !stuck)
                message = Loc.Get("Startup_PicketsIsRunningWhileItRuns");
            else
            {
                (message, icon) = ForceShowIconsMessage();
                if (stuck) { message = StuckMessage + "\n\n" + message; icon = System.Windows.MessageBoxImage.Warning; }
            }
            System.Windows.MessageBox.Show(message, "Pickets", System.Windows.MessageBoxButton.OK, icon);
            Shutdown();
        }

        private static string StuckMessage =>
            Loc.Get("Startup_AnotherCopyOfPicketsIsStuck");

        private static (string, System.Windows.MessageBoxImage) ForceShowIconsMessage() =>
            DesktopHelper.ForceShowDesktopIcons()
                ? (Loc.Get("Startup_YourDesktopIconsAreBack"), System.Windows.MessageBoxImage.Information)
                : (Loc.Get("Startup_PicketsCouldntBringYourDesktopIcons"),
                   System.Windows.MessageBoxImage.Warning);

        /// <summary>
        /// Whether the running Pickets answers within a few seconds. False when it's hung, or left
        /// behind after Windows couldn't end it: it still holds the single-instance lock, so a new
        /// launch would otherwise just hand over to it, and it will never show its window or put
        /// the desktop icons back. A Pickets from before 1.16.3 can't answer, so it counts as answering.
        /// </summary>
        private static bool RunningInstanceAnswers()
        {
            try
            {
                if (!EventWaitHandle.TryOpenExisting(PingEventName, out var ping)) return true;
                using (ping)
                {
                    if (!EventWaitHandle.TryOpenExisting(PongEventName, out var pong)) return true;
                    using (pong)
                    {
                        pong.Reset();
                        ping.Set();
                        return pong.WaitOne(TimeSpan.FromSeconds(5));
                    }
                }
            }
            catch { return true; /* can't tell: leave it be */ }
        }

        /// <summary>Builds the main window and shows it when requested. When that fails, Pickets must not run on without
        /// a window (holding the single-copy lock, so every later start would quit silently): it logs
        /// the error, gives the desktop icons back, says so and quits with exit code 1 (APP-112).</summary>
        internal static T? OpenMainWindow<T>(Func<T> create, Action<string, Exception> log, Action<string> tell,
                                             Action restoreIcons, Action<int> shutdown, string logPath) where T : class
        {
            try { return create(); }
            catch (Exception ex)
            {
                log("Startup", ex);
                try { restoreIcons(); } catch { /* best effort */ }
                tell(Loc.Format("Startup_PicketsCouldntStartTheDetailsAre", ex.Message, logPath));
                shutdown(1);
                return null;
            }
        }

        protected override void OnStartup(System.Windows.StartupEventArgs e)
        {
            // Recovery and second-instance messages can appear before we load a profile.
            Loc.Initialize(Loc.SystemDefault);
            base.OnStartup(e);

            if (RestoreIconsOnly)
            {
                RestoreIconsAndQuit();
                return;
            }

            bool windowsStartup = StartupHelper.IsWindowsStartup(e.Args);
            if (!_isPrimaryInstance)
            {
                // A stuck copy would never show its window: say so, and bring back the desktop
                // icons it may have left hidden.
                if (!RunningInstanceAnswers())
                {
                    var (message, _) = ForceShowIconsMessage();
                    System.Windows.MessageBox.Show(StuckMessage + "\n\n" + message, "Pickets",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    Shutdown();
                    return;
                }

                // Only a manual launch asks the running copy to come out of the tray.
                try
                {
                    if (!windowsStartup && EventWaitHandle.TryOpenExisting(ShowEventName, out var existing))
                        using (existing) existing.Set();
                }
                catch { /* best effort */ }
                Shutdown();
                return;
            }

            // Keep a manual launch that arrives while the fences are still loading.
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
            var main = OpenMainWindow(() =>
                {
                    var window = new MainWindow();
                    MainWindow = window;
                    window.ShowOnStartup(windowsStartup);
                    return window;
                },
                SafeLog,
                message => System.Windows.MessageBox.Show(message, "Pickets", System.Windows.MessageBoxButton.OK,
                                                          System.Windows.MessageBoxImage.Error),
                () => DesktopHelper.RestoreDesktopIconsOnExit(),
                Shutdown,
                _logPath);
            if (main == null) return; // APP-112

            // Later launches signal this event; bring the controller back from the tray.
            ThreadPool.RegisterWaitForSingleObject(_showEvent, (_, __) =>
                Dispatcher.BeginInvoke(() => main.RestoreFromTray()), null, Timeout.Infinite, executeOnlyOnce: false);

            // Answered from the UI thread, so a hung Pickets doesn't (see RunningInstanceAnswers).
            _pingEvent = new EventWaitHandle(false, EventResetMode.AutoReset, PingEventName);
            _pongEvent = new EventWaitHandle(false, EventResetMode.AutoReset, PongEventName);
            var pong = _pongEvent;
            ThreadPool.RegisterWaitForSingleObject(_pingEvent, (_, __) =>
                Dispatcher.BeginInvoke(() => { try { pong.Set(); } catch { /* exiting */ } }),
                null, Timeout.Infinite, executeOnlyOnce: false);
        }

        protected override void OnExit(System.Windows.ExitEventArgs e)
        {
            _showEvent?.Dispose();
            _pingEvent?.Dispose();
            _pongEvent?.Dispose();
            if (_isPrimaryInstance)
            {
                try { _instanceMutex.ReleaseMutex(); } catch { /* ignore */ }
            }
            _instanceMutex.Dispose();
            base.OnExit(e);
        }

        /// <summary>Where errors are logged (About → Copy diagnostics includes its end).</summary>
        internal string LogPath => _logPath;

        internal void SafeLog(string tag, Exception? ex)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logPath)!);
                File.AppendAllText(_logPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {tag}: {ex}\n----------------------------------------\n");
            }
            catch { /* ignore */ }
        }
    }
}
