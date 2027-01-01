using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Xml.Linq;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>Answers UpdateService's HTTP requests instead of GitHub: no test ever goes online.</summary>
    internal sealed class UpdSpecFakeGitHub : HttpMessageHandler
    {
        public readonly List<HttpRequestMessage> Requests = new();
        public Func<HttpRequestMessage, HttpResponseMessage> Respond = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

        /// <summary>When set, answers instead of <see cref="Respond"/>, and may take its time (or never answer).</summary>
        public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? RespondAsync;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            lock (Requests) Requests.Add(request);
            return RespondAsync != null ? RespondAsync(request, ct) : Task.FromResult(Respond(request));
        }

        public int Count { get { lock (Requests) return Requests.Count; } }

        /// <summary>Puts this handler inside UpdateService's own HttpClient (its headers stay).</summary>
        public static UpdSpecFakeGitHub Install()
        {
            var fake = new UpdSpecFakeGitHub();
            var http = (HttpClient)typeof(UpdateService).GetField("Http", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
            typeof(HttpMessageInvoker).GetField("_handler", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(http, fake);
            return fake;
        }

        public static HttpResponseMessage Json(object body) =>
            new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
    }

    // One class, so its tests (which share UpdateService's HttpClient) never run at the same time.
    [Collection("Measures time")]
    public class UpdateSpecTests
    {
        private readonly UpdSpecFakeGitHub _github = UpdSpecFakeGitHub.Install();

        private static string Arch => RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";
        private static Version Newer => new(UpdateService.CurrentVersion.Major + 1, 2, 3, 0);
        private static string WantedAsset => UpdateService.MsiAssetName(UpdateService.Kind, Arch);

        private static object Release(string tag, bool draft = false, bool prerelease = false, string? body = "Fixes", string? page = "https://example.invalid/rel",
                                      object[]? assets = null) =>
            new Dictionary<string, object?>
            {
                ["tag_name"] = tag,
                ["draft"] = draft,
                ["prerelease"] = prerelease,
                ["body"] = body,
                ["html_url"] = page,
                ["assets"] = assets ?? Array.Empty<object>(),
            }.Where(kv => kv.Value != null).ToDictionary(kv => kv.Key, kv => kv.Value);

        private UpdateInfo? Check(object release)
        {
            _github.Respond = _ => UpdSpecFakeGitHub.Json(release);
            return UpdateService.CheckAsync().GetAwaiter().GetResult();
        }

        // ----- Checking -----

        [Fact]
        public void It_asks_GitHub_for_the_latest_release_with_its_own_user_agent()
        {
            Check(Release("v0.0.1"));
            var req = Assert.Single(_github.Requests);
            // UPD-001 the latest release of chrisdfennell/Pickets
            Assert.Equal("https://api.github.com/repos/chrisdfennell/Pickets/releases/latest", req.RequestUri!.ToString());
            // UPD-001 User-Agent Pickets-Updater/<version>
            Assert.Equal("Pickets-Updater/" + UpdateService.CurrentVersion, req.Headers.UserAgent.ToString());
            Assert.Contains("application/vnd.github+json", req.Headers.Accept.ToString()); // UPD-001
        }

        [Fact]
        public void Drafts_and_prereleases_are_never_offered()
        {
            Assert.Null(Check(Release("v" + Newer, draft: true))); // UPD-005 a draft
            Assert.Null(Check(Release("v" + Newer, prerelease: true))); // UPD-005 a prerelease
            Assert.NotNull(Check(Release("v" + Newer))); // UPD-005 the same release published is offered
        }

        [Fact]
        public void Only_a_newer_version_is_offered()
        {
            var cur = UpdateService.CurrentVersion;
            Assert.Null(Check(Release($"v{cur.Major}.{cur.Minor}.{cur.Build}"))); // UPD-006 the same version, with missing parts as 0
            Assert.Null(Check(Release($"v{cur.Major}.{Math.Max(cur.Minor - 1, 0)}"))); // UPD-006 an older one
            Assert.Null(Check(Release("nightly"))); // UPD-006 a tag that isn't a version
            var next = Check(Release($"{cur.Major}.{cur.Minor}.{cur.Build + 1}"));
            // UPD-006 a newer one is offered, with or without the v
            Assert.Equal(new Version(cur.Major, cur.Minor, cur.Build + 1, 0), next!.Version);
        }

        [Theory]
        [InlineData("v{0}.2.3", "{0}.2.3.0")]
        [InlineData("V{0}.2", "{0}.2.0.0")]
        [InlineData("v{0}.2.3-beta.1", "{0}.2.3.0")]
        [InlineData("{0}.2.3+abc123", "{0}.2.3.0")]
        [InlineData("  v{0}.2.3.4  ", "{0}.2.3.4")]
        public void Tags_are_read_as_versions(string tag, string version)
        {
            int major = UpdateService.CurrentVersion.Major + 1;
            var info = Check(Release(string.Format(tag, major)));
            // UPD-006 a leading v or V and anything from + or - are ignored; missing parts count as 0
            Assert.Equal(Version.Parse(string.Format(version, major)), info!.Version);
            Assert.Equal(string.Format(tag, major), info.Tag);
        }

        [Fact]
        public void The_running_version_is_the_informational_version()
        {
            var info = typeof(UpdateService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
            var v = Version.Parse(info.Split('+', '-')[0]);
            // UPD-007 the version the app was built with
            Assert.Equal(new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0)), UpdateService.CurrentVersion);
        }

        [Fact]
        public void An_offer_carries_the_notes_page_installer_and_checksum()
        {
            var info = Check(Release("v" + Newer, body: "New things", page: "https://example.invalid/v", assets: new object[]
            {
                new { name = $"Pickets-{Arch}-portable.exe", browser_download_url = "https://example.invalid/portable" },
                new { name = WantedAsset.ToUpperInvariant(), browser_download_url = "https://example.invalid/msi", digest = "sha256:ABCDEF" },
                new { name = "Pickets-other.msi", browser_download_url = "https://example.invalid/other" },
            }))!;
            Assert.Equal("New things", info.Notes); // UPD-008 the release notes
            Assert.Equal("https://example.invalid/v", info.ReleasePageUrl); // UPD-008 the release page
            Assert.Equal("https://example.invalid/msi", info.MsiUrl); // UPD-008 the installer for this kind and architecture, ignoring case
            Assert.Equal("ABCDEF", info.MsiSha256); // UPD-008 the sha256: digest
        }

        [Fact]
        public void Without_a_page_digest_or_matching_installer_the_offer_says_so()
        {
            var info = Check(Release("v" + Newer, body: null, page: null, assets: new object[]
            {
                new { name = WantedAsset, browser_download_url = "https://example.invalid/msi", digest = "md5:123" },
            }))!;
            Assert.Equal("https://github.com/chrisdfennell/Pickets/releases", info.ReleasePageUrl); // UPD-008 the fallback page
            Assert.Equal("", info.Notes); // UPD-008 no notes
            Assert.Null(info.MsiSha256); // UPD-008 only a sha256: digest counts

            var none = Check(Release("v" + Newer, assets: new object[] { new { name = "Pickets-arm32.msi", browser_download_url = "x" } }))!;
            Assert.Null(none.MsiUrl); // UPD-008 without a matching installer the update has none
        }

        [Fact]
        public void A_failing_request_throws_so_check_now_can_say_why()
        {
            _github.Respond = _ => new HttpResponseMessage(HttpStatusCode.Forbidden);
            Assert.ThrowsAny<HttpRequestException>(() => UpdateService.CheckAsync().GetAwaiter().GetResult()); // UPD-004
        }

        // ----- Automatic checks (MainWindow's timer, on an object made without its constructor) -----

        private static MainWindow Window(bool checkForUpdates, string? skipped = null) =>
            CfgSpecKit.SettingsWindow(CfgSpecKit.TempDir(), new AppConfig { Options = { CheckForUpdates = checkForUpdates, SkippedVersion = skipped } });

        private static Exception? RunCheck(MainWindow w, bool manual)
        {
            Exception? error = null;
            // An MTA thread: if the check goes on to show a window or a message, WPF refuses
            // (it needs STA), which the tests read as "it tried to show something".
            var t = new Thread(() =>
            {
                try { ((Task)CfgSpecKit.Call(w, "CheckForUpdatesAsync", manual)!).GetAwaiter().GetResult(); }
                catch (Exception e) { error = e; }
            });
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
            Assert.True(t.Join(TimeSpan.FromSeconds(30)), "The update check didn't finish.");
            return error;
        }

        [Fact]
        public void The_first_check_is_10_seconds_after_start_then_every_24_hours_while_turned_on()
        {
            _github.Respond = _ => UpdSpecFakeGitHub.Json(Release("v0.0.1"));
            CfgSpecKit.Sta(() =>
            {
                var w = Window(checkForUpdates: true);
                CfgSpecKit.Call(w, "StartUpdateChecks");
                var timer = (DispatcherTimer)CfgSpecKit.Get(w, "_updateTimer")!;
                timer.Stop();
                Assert.Equal(TimeSpan.FromSeconds(10), timer.Interval); // UPD-002 the first check 10 seconds after start
                CfgSpecKit.FireTick(timer);
                Assert.Equal(TimeSpan.FromHours(24), timer.Interval); // UPD-002 then every 24 hours
                Assert.True(SpinWait.SpinUntil(() => _github.Count == 1, 5000), "UPD-002 a check runs while the setting is on");

                CfgSpecKit.ConfigOf(w).Options.CheckForUpdates = false; // read at each check
                CfgSpecKit.FireTick(timer);
                Thread.Sleep(200);
                Assert.True(_github.Count == 1, "UPD-002 no check while the setting is off");
            });
        }

        [Fact]
        public void An_automatic_check_that_fails_says_nothing()
        {
            _github.Respond = _ => new HttpResponseMessage(HttpStatusCode.InternalServerError);
            var error = RunCheck(Window(true), manual: false);
            Assert.True(error == null, "UPD-004 an automatic check that fails shows nothing: " + error);
            Assert.True(_github.Count == 1, "UPD-004 it did ask");
            Assert.NotNull(RunCheck(Window(true), manual: true)); // UPD-004 (Check now does report it)
        }

        [Fact]
        public void A_skipped_version_is_offered_only_when_checking_by_hand()
        {
            _github.Respond = _ => UpdSpecFakeGitHub.Json(Release("v" + Newer));
            var skipped = Newer.ToString(3);
            var quiet = RunCheck(Window(true, skipped), manual: false);
            Assert.True(quiet == null, "UPD-009 automatic checks stay quiet about a skipped version: " + quiet);

            var byHand = RunCheck(Window(true, skipped), manual: true);
            Assert.True(byHand is InvalidOperationException && byHand.Message.Contains("STA"),
                        "UPD-009 Check now offers a skipped version anyway (it went on to open the update window): " + byHand);
            var other = RunCheck(Window(true, "0.0.1"), manual: false);
            Assert.True(other is InvalidOperationException, "UPD-009 a version that wasn't skipped is offered: " + other);
        }

        [Fact]
        public void Only_one_update_window_at_a_time()
        {
            _github.Respond = _ => UpdSpecFakeGitHub.Json(Release("v" + Newer));
            var w = Window(true);
            CfgSpecKit.Set(w, "_updateDialogOpen", true);
            var error = RunCheck(w, manual: true);
            Assert.True(error == null && _github.Count == 0, "UPD-009 while the update window is open, another check does nothing");
        }

        // ----- The update window -----

        private static UpdateInfo Offer(string notes, string? msiUrl = "https://example.invalid/msi") =>
            new(Newer, "v" + Newer, notes, Path.Combine(Path.GetTempPath(), "Pickets.CfgSpecTests", "no-such-release-page.txt"), msiUrl, null);

        [Fact]
        public void The_window_shows_the_version_notes_and_three_buttons()
        {
            CfgSpecKit.Sta(() =>
            {
                var d = new UpdateDialog(Offer("  Fixed things.\n  "));
                Assert.Equal("Pickets Update", d.Title); // UPD-010
                Assert.Equal($"Pickets {Newer.ToString(3)} is available", d.TitleText.Text); // UPD-010
                Assert.Equal("Fixed things.", d.NotesBox.Text); // UPD-010 the notes, trimmed
                Assert.Equal("Skip this version", d.SkipButton.Content); // UPD-010
                Assert.Equal("Later", d.LaterButton.Content); // UPD-010
                Assert.True(d.LaterButton.IsCancel, "UPD-013 Esc is Later");
                Assert.Equal("No release notes.", new UpdateDialog(Offer("   ")).NotesBox.Text); // UPD-010
            });
        }

        [Fact]
        public void A_portable_copy_is_sent_to_the_download_page()
        {
            Assert.Equal(InstallKind.Portable, UpdateService.Kind); // the tests run from the repository: a portable copy
            CfgSpecKit.Sta(() =>
            {
                foreach (var url in new[] { "https://example.invalid/msi", null })
                {
                    var d = new UpdateDialog(Offer("x", url));
                    Assert.Equal("Open download page", d.InstallButton.Content); // UPD-011
                    // UPD-011
                    Assert.Equal($"You have {UpdateService.CurrentVersion.ToString(3)}. This copy wasn't installed with the installer, " +
                                 "so download the new version from the release page.", d.SubtitleText.Text);
                    CfgSpecKit.Call(d, "Install_Click", d, null); // the page is a missing file here: nothing opens
                    Assert.Equal("OpenedReleasePage", CfgSpecKit.Get(d, "Choice")!.ToString()); // UPD-011 it opens the page and closes
                }
            });
        }

        [Fact]
        public void The_window_says_why_it_can_or_cant_install()
        {
            var v = new Version(1, 17, 1);
            // UPD-011 a portable copy
            Assert.Equal("You have 1.17.1. This copy wasn't installed with the installer, so download the new version from the release page.",
                         UpdateDialog.Subtitle(v, installedCopy: false, hasInstaller: true, forEveryone: false));
            // UPD-015 an installed copy whose release has no installer for it
            Assert.Equal("You have 1.17.1. This release has no installer for this copy, so download the new version from the release page.",
                         UpdateDialog.Subtitle(v, installedCopy: true, hasInstaller: false, forEveryone: false));
            // UPD-012 an installed copy with its installer, just for me
            Assert.Equal("You have 1.17.1. Installing closes Pickets, updates it, and starts it again. Your fences are kept.",
                         UpdateDialog.Subtitle(v, installedCopy: true, hasInstaller: true, forEveryone: false));
            // UPD-012 for everyone: Windows asks for permission
            Assert.Equal("You have 1.17.1. Installing closes Pickets, updates it (Windows will ask for permission), and starts it again. Your fences are kept.",
                         UpdateDialog.Subtitle(v, installedCopy: true, hasInstaller: true, forEveryone: true));
        }

        [Fact]
        public void Skip_and_later_close_without_installing()
        {
            CfgSpecKit.Sta(() =>
            {
                var skip = new UpdateDialog(Offer("x"));
                CfgSpecKit.Call(skip, "Skip_Click", skip, null);
                Assert.Equal("Skip", CfgSpecKit.Get(skip, "Choice")!.ToString()); // UPD-013
                var later = new UpdateDialog(Offer("x"));
                CfgSpecKit.Call(later, "Later_Click", later, null);
                Assert.Equal("Later", CfgSpecKit.Get(later, "Choice")!.ToString()); // UPD-013
                Assert.True(CfgSpecKit.Get(later, "MsiPath") == null, "UPD-013 nothing was downloaded");
            });
        }

        // ----- Installing -----

        [Fact]
        public void The_installer_is_downloaded_to_temp_and_checked()
        {
            var bytes = Encoding.UTF8.GetBytes("pretend msi " + Guid.NewGuid());
            _github.Respond = _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) };
            var version = new Version(Newer.Major, 77, 1, 0);
            var info = new UpdateInfo(version, "v", "", "", "https://example.invalid/msi", Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
            var seen = new List<double>();
            var path = UpdateService.DownloadAsync(info, new SyncProgress(seen.Add)).GetAwaiter().GetResult();
            try
            {
                // UPD-020 %TEMP%\Pickets-Update\Pickets-<x.y.z>-<arch>.msi (this kind: not the just-for-me name)
                Assert.Equal(Path.Combine(Path.GetTempPath(), "Pickets-Update", $"Pickets-{version.ToString(3)}-{Arch}.msi"), path);
                Assert.Equal(bytes, File.ReadAllBytes(path)); // UPD-020
                Assert.Equal(1.0, seen.Last()); // UPD-020 progress reaches the end
                Assert.Equal("https://example.invalid/msi", _github.Requests.Single().RequestUri!.ToString());
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void A_download_that_does_not_match_its_checksum_is_deleted()
        {
            _github.Respond = _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[] { 1, 2, 3 }) };
            var version = new Version(Newer.Major, 77, 2, 0);
            var info = new UpdateInfo(version, "v", "", "", "https://example.invalid/msi", new string('0', 64));
            var e = Assert.Throws<InvalidDataException>(() => UpdateService.DownloadAsync(info, null).GetAwaiter().GetResult());
            Assert.Equal("The downloaded update didn't match its published checksum, so it wasn't installed.", e.Message); // UPD-021
            Assert.False(File.Exists(Path.Combine(Path.GetTempPath(), "Pickets-Update", $"Pickets-{version.ToString(3)}-{Arch}.msi")),
                         "UPD-021 the download is deleted");

            var none = new UpdateInfo(version, "v", "", "", null, null);
            var e2 = Assert.Throws<InvalidOperationException>(() => UpdateService.DownloadAsync(none, null).GetAwaiter().GetResult());
            Assert.Equal("This release has no installer for this PC.", e2.Message); // UPD-021
        }

        [Fact]
        public void A_download_that_gets_nothing_for_60_seconds_fails()
        {
            // UPD-025 the time limit
            Assert.Equal(TimeSpan.FromSeconds(60), UpdateService.StallTimeout);
            var info = new UpdateInfo(new Version(Newer.Major, 77, 3, 0), "v", "", "", "https://example.invalid/msi", null);
            try
            {
                UpdateService.StallTimeout = TimeSpan.FromSeconds(1); // 20 times the slow file's 50 ms gaps: room for a busy CI runner

                // The server never answers.
                _github.RespondAsync = async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return null!; };
                var silent = UpdateService.DownloadAsync(info, null);
                Assert.True(WaitQuietly(silent), "UPD-025 a server that never answers fails the download");
                Assert.Equal("Nothing arrived from the server for 60 seconds.", Assert.IsType<TimeoutException>(silent.Exception!.InnerException).Message); // UPD-025

                // The file stops arriving after 100 of its 1000 bytes.
                _github.RespondAsync = (_, _) =>
                {
                    var content = new StreamContent(new StallingStream(100));
                    content.Headers.ContentLength = 1000;
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
                };
                var stalled = UpdateService.DownloadAsync(info, null);
                Assert.True(WaitQuietly(stalled), "UPD-025 a file that stops arriving fails the download");
                Assert.Equal("Nothing arrived from the server for 60 seconds.", Assert.IsType<TimeoutException>(stalled.Exception!.InnerException).Message); // UPD-025

                // A slow file that keeps arriving (a piece every 50 ms, 20 pieces: 1 second in all) is not cut off.
                _github.RespondAsync = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new SlowStream(20, 50)) });
                var slow = UpdateService.DownloadAsync(info, null);
                Assert.True(WaitQuietly(slow), "the slow download didn't end");
                Assert.True(slow.IsCompletedSuccessfully, "UPD-025 a download that keeps arriving never times out: " + slow.Exception?.InnerException?.Message);
                File.Delete(slow.Result);
            }
            finally
            {
                UpdateService.StallTimeout = TimeSpan.FromSeconds(60);
                _github.RespondAsync = null;
            }
        }

        [Fact]
        public void Only_closing_the_window_ends_a_download_quietly()
        {
            var timedOut = new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout of 300 seconds elapsing.");
            // UPD-026 a canceled request that isn't the window closing is a failed download
            Assert.Equal("The update couldn't be downloaded: " + timedOut.Message, UpdateDialog.DownloadFailureText(timedOut, closedByUser: false));
            // UPD-026 UPD-022 any other failure shows its reason
            Assert.Equal("The update couldn't be downloaded: Nothing arrived from the server for 60 seconds.",
                         UpdateDialog.DownloadFailureText(new TimeoutException("Nothing arrived from the server for 60 seconds."), closedByUser: false));
            Assert.Null(UpdateDialog.DownloadFailureText(new OperationCanceledException(), closedByUser: true)); // UPD-026 the window closed: nothing to show
        }

        /// <summary>Waits up to 10 seconds for <paramref name="task"/>; true when it ended (well or not).</summary>
        private static bool WaitQuietly(Task task)
        {
            try { return task.Wait(TimeSpan.FromSeconds(10)); }
            catch (AggregateException) { return true; }
        }

        /// <summary>Gives <c>first</c> bytes, then waits until the reader gives up.</summary>
        private sealed class StallingStream : Stream
        {
            private int _left;
            public StallingStream(int first) => _left = first;
            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
            {
                if (_left > 0)
                {
                    int n = Math.Min(_left, buffer.Length);
                    _left -= n;
                    return n;
                }
                await Task.Delay(Timeout.Infinite, ct);
                return 0;
            }
            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
            public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        /// <summary>Gives one byte every <c>ms</c> milliseconds, <c>pieces</c> times, then ends.</summary>
        private sealed class SlowStream : Stream
        {
            private int _left;
            private readonly int _ms;
            public SlowStream(int pieces, int ms) { _left = pieces; _ms = ms; }
            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
            {
                if (_left == 0) return 0;
                await Task.Delay(_ms, ct);
                _left--;
                buffer.Span[0] = 42;
                return 1;
            }
            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
            public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count, CancellationToken.None).GetAwaiter().GetResult();
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        private sealed class SyncProgress : IProgress<double>
        {
            private readonly Action<double> _report;
            public SyncProgress(Action<double> report) => _report = report;
            public void Report(double value) => _report(value);
        }

        [Fact]
        public void The_helper_waits_installs_quietly_with_a_log_and_restarts_Pickets()
        {
            var script = UpdateService.BuildInstallScript(@"C:\T\Pickets-9.0.0-x64.msi", @"C:\Program Files\Pickets\Pickets.exe", 4242, @"C:\T\install.log");
            // UPD-023 waits up to 60 seconds for Pickets (its process id) to exit
            Assert.StartsWith("try { Wait-Process -Id 4242 -Timeout 60 -ErrorAction SilentlyContinue } catch {}\n", script);
            // UPD-023 msiexec /i "<msi>" /passive /norestart /l*v "<log>", waited for
            Assert.Contains("Start-Process msiexec.exe -ArgumentList @('/i', '\"C:\\T\\Pickets-9.0.0-x64.msi\"', '/passive', '/norestart', '/l*v', '\"C:\\T\\install.log\"') -Wait\n", script);
            Assert.EndsWith("Start-Process 'C:\\Program Files\\Pickets\\Pickets.exe'\n", script); // UPD-023 then starts Pickets again

            var quoted = UpdateService.BuildInstallScript(@"C:\it's\a.msi", @"C:\it's\Pickets.exe", 1, @"C:\it's\install.log");
            Assert.Contains("'\"C:\\it''s\\a.msi\"'", quoted); // UPD-023 quotes are passed safely
            Assert.EndsWith("Start-Process 'C:\\it''s\\Pickets.exe'\n", quoted); // UPD-023
        }

        // ----- Install kinds -----

        [Fact]
        public void Each_kind_and_architecture_has_its_installer_name()
        {
            Assert.Equal("Pickets-arm64.msi", UpdateService.MsiAssetName(InstallKind.AllUsers, "arm64")); // UPD-031
            Assert.Equal("Pickets-x64-user.msi", UpdateService.MsiAssetName(InstallKind.JustMe, "x64")); // UPD-031
            Assert.Equal("Pickets-x64.msi", UpdateService.MsiAssetName(InstallKind.Portable, "x64")); // UPD-031 a portable copy looks for the for-everyone name
            var arch = (string)typeof(UpdateService).GetProperty("Arch", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
            Assert.Equal(Arch, arch); // UPD-031 arm64 on ARM64, x64 otherwise
        }

        [Fact]
        public void A_folder_inside_program_files_x86_or_user_programs_with_odd_case_counts()
        {
            var pf = new[] { @"C:\Program Files\", @"D:\PF86" };
            Assert.Equal(InstallKind.AllUsers, UpdateService.KindOf(@"d:\pf86\Pickets\", pf, @"C:\U\Programs")); // UPD-030 Program Files (x86) too, ignoring case
            Assert.Equal(InstallKind.JustMe, UpdateService.KindOf(@"c:\u\PROGRAMS\Pickets\", pf, @"C:\U\Programs\")); // UPD-030
            Assert.Equal(InstallKind.Portable, UpdateService.KindOf(@"C:\Program Files", pf, @"C:\U\Programs")); // UPD-030 only inside, not the folder itself
            Assert.Equal(InstallKind.Portable, UpdateService.KindOf(@"C:\Tools\", new[] { "" }, "")); // UPD-030 unknown folders don't match everything
        }

        // ----- The installers (Package.wxs, Pickets.Installer.wixproj) -----

        private static readonly XNamespace Wix = "http://wixtoolset.org/schemas/v4/wxs";
        private static XDocument Wxs() => XDocument.Parse(CfgSpecKit.ReadRepoFile(@"Pickets.Installer\Package.wxs"));
        private static string WxsText() => CfgSpecKit.ReadRepoFile(@"Pickets.Installer\Package.wxs");
        private static XDocument Wixproj() => XDocument.Parse(CfgSpecKit.ReadRepoFile(@"Pickets.Installer\Pickets.Installer.wixproj"));

        [Fact]
        public void Both_installers_are_Pickets_by_Fennell_with_the_whole_app()
        {
            var package = Wxs().Root!.Element(Wix + "Package")!;
            Assert.Equal("Pickets", (string?)package.Attribute("Name")); // UPD-040
            Assert.Equal("Fennell", (string?)package.Attribute("Manufacturer")); // UPD-040
            Assert.Equal("$(var.ProductVersion)", (string?)package.Attribute("Version")); // UPD-040 the version from the build
            Assert.Equal("yes", (string?)package.Attribute("Compressed")); // UPD-040
            Assert.Equal("yes", (string?)package.Element(Wix + "MediaTemplate")!.Attribute("EmbedCab")); // UPD-040 compressed into the MSI
            Assert.Equal("$(var.PublishDir)\\**", (string?)package.Descendants(Wix + "Files").Single().Attribute("Include")); // UPD-040 the whole published folder
            var props = package.Elements(Wix + "Property").ToDictionary(p => (string)p.Attribute("Id")!, p => (string?)p.Attribute("Value"));
            Assert.Equal("https://github.com/chrisdfennell/Pickets", props["ARPHELPLINK"]); // UPD-040
            Assert.Equal("AppIcon", props["ARPPRODUCTICON"]); // UPD-040 the app icon in Add/Remove Programs
        }

        [Fact]
        public void For_everyone_is_per_machine_in_program_files_and_just_for_me_is_per_user_in_local_programs()
        {
            var text = WxsText();
            var perUser = Between(text, "<?if $(var.PerUser) = true ?>", "<?else?>");
            var perMachine = Between(text, "<?else?>", "<?endif?>");
            Assert.Contains("<?define Scope = \"perUser\" ?>", perUser); // UPD-041 just for me is per-user
            Assert.Contains("<?define Scope = \"perMachine\" ?>", perMachine); // UPD-041 for everyone is per-machine
            Assert.Contains("Scope=\"$(var.Scope)\"", text); // UPD-041

            var dirs = text.Substring(text.IndexOf("<!-- Install location", StringComparison.Ordinal));
            var userDirs = Between(dirs, "<?if $(var.PerUser) = true ?>", "<?else?>");
            var machineDirs = Between(dirs, "<?else?>", "<?endif?>");
            // UPD-041 %LocalAppData%\Programs\Pickets
            Assert.Matches("<StandardDirectory Id=\"LocalAppDataFolder\">\\s*<Directory Id=\"UserProgramsFolder\" Name=\"Programs\">\\s*<Directory Id=\"INSTALLFOLDER\" Name=\"Pickets\" />", userDirs);
            // UPD-041 Program Files\Pickets (64-bit on 64-bit Windows)
            Assert.Matches("<StandardDirectory Id=\"ProgramFiles6432Folder\">\\s*<Directory Id=\"INSTALLFOLDER\" Name=\"Pickets\" />", machineDirs);
        }

        private static string Between(string text, string start, string end)
        {
            int a = text.IndexOf(start, StringComparison.Ordinal);
            Assert.True(a >= 0, "missing " + start);
            a += start.Length;
            int b = text.IndexOf(end, a, StringComparison.Ordinal);
            Assert.True(b >= 0, "missing " + end);
            return text.Substring(a, b - a);
        }

        [Fact]
        public void The_upgrade_codes_never_change_and_downgrades_are_refused()
        {
            var text = WxsText();
            // UPD-042 just for me
            Assert.Contains("<?define UpgradeCode = \"5F1D3C9A-7B2E-4E84-A6C1-0D9B8E2F4A71\" ?>", Between(text, "<?if $(var.PerUser) = true ?>", "<?else?>"));
            // UPD-042 for everyone
            Assert.Contains("<?define UpgradeCode = \"B8E7B0C2-2F4A-4C9E-9D3F-7A1E6C5D4B30\" ?>", Between(text, "<?else?>", "<?endif?>"));
            var package = Wxs().Root!.Element(Wix + "Package")!;
            Assert.Equal("$(var.UpgradeCode)", (string?)package.Attribute("UpgradeCode")); // UPD-042
            // UPD-042 an older installer stops with this message
            Assert.Equal("A newer version of [ProductName] is already installed.", (string?)package.Element(Wix + "MajorUpgrade")!.Attribute("DowngradeErrorMessage"));
        }

        [Fact]
        public void The_start_menu_gets_Pickets_and_restore_desktop_icons()
        {
            var shortcuts = Wxs().Descendants(Wix + "StandardDirectory").Single(d => (string?)d.Attribute("Id") == "ProgramMenuFolder")
                                 .Descendants(Wix + "Shortcut").ToList();
            // UPD-043 two Start menu entries
            Assert.Equal(new[] { "Pickets", "Pickets - Restore desktop icons" }, shortcuts.Select(s => (string?)s.Attribute("Name")));
            Assert.All(shortcuts, s => Assert.Equal("[INSTALLFOLDER]Pickets.exe", (string?)s.Attribute("Target"))); // UPD-043
            Assert.Equal("--restore-icons", (string?)shortcuts[1].Attribute("Arguments")); // UPD-043
            Assert.Equal("Show your desktop icons again if Pickets stopped unexpectedly", (string?)shortcuts[1].Attribute("Description")); // UPD-043
            Assert.Null(shortcuts[0].Attribute("Arguments")); // UPD-043 the plain one starts Pickets
        }

        [Fact]
        public void A_desktop_shortcut_unless_unticked_or_DESKTOPSHORTCUT_0()
        {
            var doc = Wxs();
            var prop = doc.Descendants(Wix + "Property").Single(p => (string?)p.Attribute("Id") == "DESKTOPSHORTCUT");
            // UPD-044 a first install makes the shortcut without being asked to
            Assert.Equal("1", DesktopShortcut(doc, upgrade: false, shortcutOnDesktop: false, given: null));
            // UPD-044 DESKTOPSHORTCUT=0 on a silent install makes none
            Assert.Equal("0", DesktopShortcut(doc, upgrade: false, shortcutOnDesktop: false, given: "0"));
            Assert.Equal("yes", (string?)prop.Attribute("Secure")); // UPD-044 the choice reaches the install
            var component = doc.Descendants(Wix + "Component").Single(c => (string?)c.Attribute("Id") == "DesktopShortcut");
            Assert.Equal("DESKTOPSHORTCUT = \"1\"", (string?)component.Attribute("Condition")); // UPD-044 DESKTOPSHORTCUT=0 makes none
            Assert.Equal("Pickets", (string?)component.Element(Wix + "Shortcut")!.Attribute("Name")); // UPD-044
            var box = doc.Descendants(Wix + "Control").Single(c => (string?)c.Attribute("Id") == "DesktopShortcutCheckBox");
            Assert.Equal("DESKTOPSHORTCUT", (string?)box.Attribute("Property")); // UPD-044 the Options page's checkbox
            Assert.Equal("Create a &desktop shortcut", (string?)box.Attribute("Text")); // UPD-044
            // UPD-044 unticked in the wizard stays unticked: no Property-table default for the install to fall back to
            Assert.Null(prop.Attribute("Value"));
        }

        [Fact]
        public void An_upgrade_makes_the_desktop_shortcut_only_when_it_is_on_the_desktop_now()
        {
            var doc = Wxs();
            // UPD-048 unticked or deleted before: the upgrade makes none
            Assert.Null(DesktopShortcut(doc, upgrade: true, shortcutOnDesktop: false, given: null));
            // UPD-048 still on the desktop: the upgrade keeps it
            Assert.Equal("1", DesktopShortcut(doc, upgrade: true, shortcutOnDesktop: true, given: null));
            // UPD-048 DESKTOPSHORTCUT given to the upgrade decides
            Assert.Equal("1", DesktopShortcut(doc, upgrade: true, shortcutOnDesktop: false, given: "1"));
            Assert.Equal("0", DesktopShortcut(doc, upgrade: true, shortcutOnDesktop: true, given: "0")); // UPD-048

            // UPD-048 it looks for the shortcut's own file, on the desktop it is put on (Public for everyone, the user's for just me)
            var search = doc.Descendants(Wix + "Property").Single(p => (string?)p.Attribute("Id") == "PICKETSDESKTOPLNK")
                            .Element(Wix + "DirectorySearch")!;
            Assert.Equal("[DesktopFolder]", (string?)search.Attribute("Path")); // UPD-048
            Assert.Equal("0", (string?)search.Attribute("Depth")); // UPD-048 only the desktop itself
            var shortcut = doc.Descendants(Wix + "Component").Single(c => (string?)c.Attribute("Id") == "DesktopShortcut").Element(Wix + "Shortcut")!;
            // UPD-048 the file the old version's shortcut is
            Assert.Equal((string?)shortcut.Attribute("Name") + ".lnk", (string?)search.Element(Wix + "FileSearch")!.Attribute("Name"));
            Assert.Equal("DesktopFolder", (string?)shortcut.Parent!.Parent!.Attribute("Id")); // UPD-048 the shortcut is on that desktop
        }

        /// <summary>DESKTOPSHORTCUT as the install sees it: the Property-table default (or the value given on the
        /// command line), then every SetProperty for it that runs after AppSearch, in order. <paramref name="upgrade"/>
        /// sets WIX_UPGRADE_DETECTED (MajorUpgrade), <paramref name="shortcutOnDesktop"/> the AppSearch result.</summary>
        private static string? DesktopShortcut(XDocument doc, bool upgrade, bool shortcutOnDesktop, string? given)
        {
            var props = new Dictionary<string, string>();
            var table = (string?)doc.Descendants(Wix + "Property").Single(p => (string?)p.Attribute("Id") == "DESKTOPSHORTCUT").Attribute("Value");
            if (given != null) props["DESKTOPSHORTCUT"] = given;
            else if (table != null) props["DESKTOPSHORTCUT"] = table;
            if (upgrade) props["WIX_UPGRADE_DETECTED"] = "{OLD-PRODUCT-CODE}";
            if (shortcutOnDesktop) props["PICKETSDESKTOPLNK"] = @"C:\Users\Public\Desktop\Pickets.lnk";
            foreach (var set in doc.Descendants(Wix + "SetProperty").Where(p => (string?)p.Attribute("Id") == "DESKTOPSHORTCUT"))
            {
                Assert.Equal("AppSearch", (string?)set.Attribute("After")); // decided once the search has run
                Assert.Equal("first", (string?)set.Attribute("Sequence")); // once: the wizard's choice isn't overwritten
                if (MsiCondition.Evaluate((string?)set.Attribute("Condition") ?? "", props))
                    props["DESKTOPSHORTCUT"] = (string)set.Attribute("Value")!;
            }
            return props.TryGetValue("DESKTOPSHORTCUT", out var v) ? v : null;
        }

        [Fact]
        public void The_wizard_goes_welcome_options_ready_and_offers_no_modify()
        {
            var doc = Wxs();
            var publishes = doc.Descendants(Wix + "Publish").ToList();
            Assert.Contains(publishes, p => (string?)p.Attribute("Dialog") == "WelcomeDlg" && (string?)p.Attribute("Value") == "OptionsDlg"); // UPD-045 Welcome → Options
            Assert.Contains(publishes, p => (string?)p.Attribute("Dialog") == "OptionsDlg" && (string?)p.Attribute("Control") == "Next" && (string?)p.Attribute("Value") == "VerifyReadyDlg"); // UPD-045 Options → ready
            Assert.Contains(publishes, p => (string?)p.Attribute("Dialog") == "ExitDialog" && (string?)p.Attribute("Event") == "EndDialog"); // UPD-045 finish
            var noModify = doc.Descendants(Wix + "Property").Single(p => (string?)p.Attribute("Id") == "ARPNOMODIFY");
            Assert.Equal("1", (string?)noModify.Attribute("Value")); // UPD-045 no Modify in Add/Remove Programs
        }

        [Fact]
        public void The_installer_project_defaults_to_1_0_0_0_for_everyone_with_separate_intermediate_files()
        {
            var props = Wixproj().Descendants("PropertyGroup").Elements().ToList();
            string Prop(string name, string condition) => props.Single(p => p.Name.LocalName == name && ((string?)p.Attribute("Condition") ?? "").Contains(condition)).Value;
            Assert.Equal("1.0.0.0", Prop("ProductVersion", "''")); // UPD-046 1.0.0.0 without a version from the build
            Assert.Equal("false", Prop("PerUser", "''")); // UPD-046 for everyone unless PerUser is true
            Assert.Equal(@"obj\$(Platform)\$(Configuration)\user\", Prop("IntermediateOutputPath", "'true'")); // UPD-046 its own intermediate files
            Assert.Contains("PerUser=$(PerUser)", Prop("DefineConstants", "")); // UPD-046 PerUser reaches Package.wxs
            Assert.Contains("ProductVersion=$(ProductVersion)", Prop("DefineConstants", "")); // UPD-046
        }
    }

    /// <summary>Enough of Windows Installer's condition syntax to read Package.wxs: property names (true when set),
    /// "quoted" strings, =, &lt;&gt;, NOT, AND, OR and parentheses.</summary>
    internal static class MsiCondition
    {
        public static bool Evaluate(string condition, IReadOnlyDictionary<string, string> props)
        {
            var tokens = System.Text.RegularExpressions.Regex.Matches(condition, "\"[^\"]*\"|<>|=|[()]|[A-Za-z_][A-Za-z0-9_.]*")
                .Select(m => m.Value).ToList();
            int at = 0;
            bool result = Or();
            Assert.True(at == tokens.Count, "couldn't read the condition " + condition);
            return result;

            string? Peek() => at < tokens.Count ? tokens[at] : null;
            bool Is(string word) => string.Equals(Peek(), word, StringComparison.OrdinalIgnoreCase);
            bool Or() { bool v = And(); while (Is("OR")) { at++; v = And() | v; } return v; }
            bool And() { bool v = Not(); while (Is("AND")) { at++; v = Not() & v; } return v; }
            bool Not()
            {
                if (Is("NOT")) { at++; return !Not(); }
                if (Is("(")) { at++; bool v = Or(); Assert.Equal(")", tokens[at++]); return v; }
                string? left = Value(tokens[at++]);
                if (Is("=") || Is("<>"))
                {
                    bool equal = tokens[at++] == "=";
                    string? right = Value(tokens[at++]);
                    return (left ?? "") == (right ?? "") ? equal : !equal;
                }
                return !string.IsNullOrEmpty(left);
            }
            string? Value(string token) => token.StartsWith('"') ? token.Trim('"') : props.TryGetValue(token, out var v) ? v : null;
        }
    }
}
