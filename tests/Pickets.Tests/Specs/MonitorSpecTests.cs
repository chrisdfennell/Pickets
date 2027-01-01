using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    // SystemMonitor keeps its state in statics (viewers, the timer, availability, the public IP),
    // so every test here that touches it runs on its own, one at a time.
    [CollectionDefinition("SystemMonitor state", DisableParallelization = true)]
    public class SystemMonitorStateCollection { }

    /// <summary>docs/specs/monitor.md: what a tile shows for a reading, and the arithmetic behind it.</summary>
    [Collection("SystemMonitor state")]
    public class MonitorSpecTests : IDisposable
    {
        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

        public MonitorSpecTests()
        {
            // The texts below are the ones an English (US) Windows shows.
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
        }

        public void Dispose() => CultureInfo.CurrentCulture = _culture;

        private const ulong GB = 1024UL * 1024 * 1024;

        private static MonitorTile Tile(string kind, string? drive = null)
        {
            var config = new MonitorTileConfig { Kind = kind, Drive = drive };
            return new MonitorTile(config, kind + ":" + drive, MonitorLayout.Label(config));
        }

        private static MonitorTile Show(string kind, SystemSnapshot s, AppOptions? o = null, string? drive = null)
        {
            var tile = Tile(kind, drive);
            FenceWindow.UpdateTile(tile, s, o ?? new AppOptions());
            return tile;
        }

        // ---------- Kinds of tile ----------

        [Fact]
        public void There_are_ten_kinds_of_tile_with_titles_descriptions_and_visuals()
        {
            // MON-001 the kinds, their order and the keys config.json stores
            Assert.Equal(new[] { "cpu", "cores", "memory", "gpu", "disk", "diskio", "network", "netinfo", "battery", "clock" },
                         MonitorMetrics.All);
            // MON-001 their titles
            Assert.Equal(new[] { "CPU", "CPU cores", "Memory", "GPU", "Disk space", "Disk activity", "Network", "Network info", "Battery", "Clock" },
                         MonitorMetrics.All.Select(MonitorMetrics.Title));
            // MON-002 their descriptions
            Assert.Equal(new[]
            {
                "Processor usage", "Usage of each processor core", "Memory in use", "Graphics processor usage",
                "Free space on a drive", "Read and write speed of your drives", "Download and upload speed",
                "Connection name and IP address", "Charge and time left", "Time and date"
            }, MonitorMetrics.All.Select(MonitorMetrics.Description));
            // MON-003 line graphs, fill bars, a bar per core, or nothing
            Assert.Equal(new[]
            {
                MonitorVisual.Graph, MonitorVisual.Bars, MonitorVisual.Graph, MonitorVisual.Graph, MonitorVisual.Bar,
                MonitorVisual.Graph, MonitorVisual.Graph, MonitorVisual.None, MonitorVisual.Bar, MonitorVisual.None
            }, MonitorMetrics.All.Select(MonitorMetrics.Visual));
            Assert.True(Tile("cores").ShowsBars && Tile("disk", "C:").ShowsBar && Tile("network").ShowsGraph,
                        "MON-003 a tile shows the visual of its kind");
            Assert.False(Tile("netinfo").ShowsGraph || Tile("netinfo").ShowsBar || Tile("clock").ShowsBars,
                         "MON-003 Network info and Clock tiles show no graph or bar");

            Assert.DoesNotContain(MonitorMetrics.All, k => k.Contains("temp") || k.Contains("fan"));
            Assert.True(MonitorMetrics.All.All(k => !MonitorMetrics.Title(k).Contains("Temperature") && !MonitorMetrics.Title(k).Contains("Fan")),
                        "MON-005 no tile for temperatures or fan speeds");
        }

        [Fact]
        public void Tiles_are_saved_in_order_with_kind_drive_label_and_graph()
        {
            var fresh = new MonitorTileConfig();
            Assert.True(fresh.Graph && fresh.Label == null && fresh.Drive == null, "MON-004 a new tile shows its graph and has no name or drive");

            var m = new FenceModel
            {
                Name = "System",
                IsMonitor = true,
                Tiles = new()
                {
                    new() { Kind = "disk", Drive = "D:", Label = "Games", Graph = false },
                    new() { Kind = "cpu" },
                }
            };
            var json = JsonSerializer.Serialize(m);
            Assert.Contains("\"Tiles\":[{\"Kind\":\"disk\",\"Drive\":\"D:\",\"Label\":\"Games\",\"Graph\":false},{\"Kind\":\"cpu\",\"Drive\":null,\"Label\":null,\"Graph\":true}]",
                            json); // MON-004 the Tiles list in config.json
            var back = JsonSerializer.Deserialize<FenceModel>(json)!;
            // MON-185 a monitor loads back with its tiles, in order
            Assert.Equal(new[] { "disk D: Games False", "cpu   True" },
                         back.Tiles!.Select(t => $"{t.Kind} {t.Drive} {t.Label} {t.Graph}"));
            Assert.True(back.IsMonitor, "MON-185 IsMonitor is saved");
        }

        [Fact]
        public void A_tile_shows_an_ellipsis_until_its_first_reading()
        {
            Assert.Equal("…", Tile("cpu").Value); // MON-006 before the first reading
            // MON-006 a reading without the tile's value leaves it as it was
            Assert.Equal("…", Show("gpu", new SystemSnapshot { GpuPercent = null }).Value);
        }

        // ---------- A new monitor ----------

        [Fact]
        public void Disk_space_tiles_are_for_fixed_drives_that_are_ready()
        {
            var expected = DriveInfo.GetDrives()
                .Where(d => { try { return d.DriveType == DriveType.Fixed && d.IsReady && d.TotalSize > 0; } catch { return false; } })
                .Select(d => d.Name.TrimEnd('\\')).ToList();
            var drives = SystemMonitor.FixedDrives();
            // MON-015 the fixed drives that are ready, named "C:"
            Assert.Equal(expected, drives.Select(d => d.Name));
            Assert.True(drives.All(d => !d.Name.EndsWith("\\") && d.TotalBytes > 0), "MON-015 names without the backslash, with a size");
            // MON-010 a new monitor: CPU, Memory, GPU, a disk tile per fixed drive, Network, Battery
            Assert.Equal(new[] { "cpu", "memory", "gpu" }.Concat(expected.Select(d => "disk" + d)).Concat(new[] { "network", "battery" }),
                         MonitorLayout.Defaults(drives.Select(d => d.Name)).Select(t => t.Kind + t.Drive));
        }

        [Fact]
        public void A_monitor_with_an_empty_tile_list_keeps_it()
        {
            var empty = new List<MonitorTileConfig>();
            var m = new FenceModel { IsMonitor = true, Tiles = empty, Metrics = new() { "cpu" } };
            Assert.False(MonitorLayout.Normalize(m, new[] { "C:" }), "MON-022 a monitor with Tiles, even empty, is left alone");
            Assert.Same(empty, m.Tiles);
            Assert.Empty(m.Tiles!);
        }

        [Fact]
        public void A_blank_name_is_no_name()
        {
            // MON-030 a name of spaces doesn't count; the drive's label or "Disk D:" does
            Assert.Equal("Disk D:", MonitorLayout.Label(new MonitorTileConfig { Kind = "disk", Drive = "D:", Label = "   " }, " "));
            // MON-030 other tiles go by their kind's title
            Assert.Equal("Network info", MonitorLayout.Label(new MonitorTileConfig { Kind = "netinfo", Label = "" }));
        }

        // ---------- Processor and memory ----------

        [Fact]
        public void Cpu_tile()
        {
            var tile = Show("cpu", new SystemSnapshot { CpuPercent = 37.4 });
            Assert.Equal("37%", tile.Value); // MON-041 the value
            Assert.True(tile.Detail.StartsWith("Up ") && tile.Detail == "Up " + FenceWindow.Uptime(), "MON-041 the detail is the uptime");
            Assert.Equal(new[] { 0.374 }, tile.Graph.Select(v => Math.Round(v, 6))); // MON-041 MON-092 a graph of the percentage, top 100
            Assert.Equal("CPU, 37 percent", tile.Spoken); // MON-110 what a screen reader says
            Assert.Equal(0, tile.Level);
        }

        [Fact]
        public void Uptime_reads_days_hours_or_minutes()
        {
            var t = TimeSpan.FromMilliseconds(Environment.TickCount64);
            string pattern = t.TotalDays >= 1 ? @"^\d+ d \d+ h$" : t.TotalHours >= 1 ? @"^\d+ h \d+ min$" : @"^\d+ min$";
            Assert.Matches(pattern, FenceWindow.Uptime()); // MON-041 "2 d 5 h", "3 h 12 min" or "45 min"
            if (t.TotalDays >= 1)
                Assert.StartsWith($"{(int)t.TotalDays} d ", FenceWindow.Uptime()); // MON-041 whole days first
        }

        [Fact]
        public void Cpu_cores_tile()
        {
            var tile = Show("cores", new SystemSnapshot { CoreLoads = new[] { 100.0, 10, 0, 54 } });
            Assert.Equal("41%", tile.Value); // MON-043 the average of the cores
            Assert.Equal("4 logical cores", tile.Detail); // MON-043
            Assert.Equal(new[] { 1.0, 0.1, 0, 0.54 }, tile.Bars); // MON-043 MON-092 one bar per core, 100% on top
            Assert.Equal("CPU cores, 41 percent across 4 cores, busiest 100 percent", tile.Spoken); // MON-110
            Assert.Equal("1 core", Show("cores", new SystemSnapshot { CoreLoads = new[] { 5.0 } }).Detail); // MON-043 one core

            var none = Show("cores", new SystemSnapshot());
            Assert.True(none.Value == "…" && none.Bars.Count == 0, "MON-043 with no core readings the tile is left as it was");

            // MON-100 the cores tile warns by the average (77.5), not by the busiest core
            Assert.Equal(1, Show("cores", new SystemSnapshot { CoreLoads = new[] { 95.0, 95, 60, 60 } }).Level);
        }

        [Fact]
        public void Memory_tile()
        {
            var tile = Show("memory", new SystemSnapshot { MemoryUsed = 6 * GB, MemoryTotal = 8 * GB });
            Assert.Equal("75%", tile.Value); // MON-044 the share in use
            Assert.Equal("6 GB of 8 GB", tile.Detail); // MON-044
            Assert.Equal(new[] { 0.75 }, tile.Graph); // MON-044 MON-092 graph of the percentage, top 100
            Assert.Equal("Memory, 75 percent used, 6 GB of 8 GB, high", tile.Spoken); // MON-110 MON-106
            Assert.Equal("0%", Show("memory", new SystemSnapshot()).Value); // MON-044 0% when the total is unknown
        }

        [Fact]
        public void Gpu_tile_and_reading()
        {
            var tile = Show("gpu", new SystemSnapshot { GpuPercent = 35 });
            Assert.Equal("35%", tile.Value); // MON-046
            Assert.Equal("Graphics", tile.Detail); // MON-046
            Assert.Equal(new[] { 0.35 }, tile.Graph); // MON-046 MON-092
            Assert.Equal("GPU, 35 percent", tile.Spoken); // MON-110

            // MON-045 a negative value counts as 0, so it can't lower the engine's sum
            Assert.Equal(20, SystemMonitor.GpuPercent(new[] { ("pid_1_luid_a_eng_0", 20.0), ("pid_2_luid_a_eng_0", -50.0) }));
            // MON-045 the engine is the instance name from "luid_" on, in any case
            Assert.Equal(30, SystemMonitor.GpuPercent(new[] { ("pid_1_LUID_a_eng_0", 10.0), ("pid_2_luid_A_eng_0", 20.0) }));
        }

        // ---------- Drives ----------

        [Fact]
        public void Disk_space_tile()
        {
            var s = new SystemSnapshot { Drives = new[] { new DriveSample("C:", "Windows", (long)(100 * GB), (long)(29 * GB)) } };
            var tile = Show("disk", s, drive: "C:");
            Assert.Equal("29 GB free", tile.Value); // MON-050
            Assert.Equal("71% of 100 GB used", tile.Detail); // MON-050
            Assert.Equal(0.71, tile.Fraction, 6); // MON-050 the bar is the used share
            Assert.Equal("Disk C:, 29 GB free of 100 GB", tile.Spoken); // MON-111

            var other = Show("disk", s, drive: "D:");
            Assert.True(other.Value == "…" && other.Fraction == 0, "MON-050 a reading without the drive leaves the tile as it was");

            var full = new SystemSnapshot { Drives = new[] { new DriveSample("C:", "", (long)(100 * GB), (long)(8 * GB)) } };
            var nearly = Show("disk", full, drive: "C:");
            Assert.True(nearly.Level == 1 && nearly.Spoken.EndsWith(", nearly full"), "MON-101 MON-106 92% used is amber, nearly full");
            full = new SystemSnapshot { Drives = new[] { new DriveSample("C:", "", (long)(100 * GB), (long)(3 * GB)) } };
            var almost = Show("disk", full, drive: "C:");
            Assert.True(almost.Level == 2 && almost.Spoken.EndsWith(", almost full"), "MON-101 MON-106 97% used is red, almost full");
        }

        [Fact]
        public void Counters_are_read_by_their_English_names()
        {
            Assert.Equal(@"\PhysicalDisk(_Total)\Disk Read Bytes/sec", SystemMonitor.DiskReadPath); // MON-051
            Assert.Equal(@"\PhysicalDisk(_Total)\Disk Write Bytes/sec", SystemMonitor.DiskWritePath); // MON-051
            Assert.Equal(@"\GPU Engine(*)\Utilization Percentage", SystemMonitor.GpuPath); // MON-051
        }

        [Fact]
        public void Disk_activity_tile()
        {
            var s = new SystemSnapshot { DiskReadBytesPerSec = 1024 * 1024, DiskWriteBytesPerSec = 2 * 1024 * 1024 };
            var tile = Show("diskio", s);
            Assert.Equal("3 MB/s", tile.Value); // MON-052 read and write added up
            Assert.Equal("R 1 MB/s · W 2 MB/s", tile.Detail); // MON-052
            Assert.Equal("Disk activity, reading 1 MB/s, writing 2 MB/s", tile.Spoken); // MON-111
            Assert.Equal(new[] { 1.0 }, tile.Graph); // MON-052 MON-093 the graph scales to the largest reading
            Assert.Equal(0, tile.Level); // MON-103 disk activity never warns

            var bits = Show("diskio", s, new AppOptions { MonitorNetworkBits = true });
            Assert.Equal("25 Mbps", bits.Value); // MON-082 Show speeds in bits applies to disk activity

            var half = Show("diskio", new SystemSnapshot { DiskReadBytesPerSec = 5 });
            Assert.True(half.Value == "…" && half.Graph.Count == 0, "MON-052 a reading without both speeds leaves the tile as it was");
        }

        // ---------- Network ----------

        [Fact]
        public void Network_tile()
        {
            var s = new SystemSnapshot { NetDownBytesPerSec = 2 * 1024 * 1024, NetUpBytesPerSec = 300 * 1024 };
            var tile = Show("network", s);
            Assert.Equal("↓ 2 MB/s", tile.Value); // MON-062
            Assert.Equal("↑ 300 KB/s", tile.Detail); // MON-062
            Assert.Equal("↓ 2 MB/s  ↑ 300 KB/s", tile.Compact); // MON-062 MON-129 the list row shows both
            Assert.Equal("Network, receiving 2 MB/s, sending 300 KB/s", tile.Spoken); // MON-111
            Assert.Equal(new[] { 1.0 }, tile.Graph); // MON-062 a graph of both added up, scaled to its peak
            Assert.Equal(0, tile.Level); // MON-103 network never warns

            var bits = Show("network", s, new AppOptions { MonitorNetworkBits = true });
            Assert.Equal("↓ 17 Mbps", bits.Value); // MON-082 Show speeds in bits applies to the network tile
            Assert.Equal("↑ 2.5 Mbps", bits.Detail); // MON-082
            Assert.False(new AppOptions().MonitorNetworkBits, "MON-082 speeds in bits is off by default");
        }

        [Fact]
        public void Network_info_tile()
        {
            var offline = Show("netinfo", new SystemSnapshot());
            Assert.Equal("Offline", offline.Value); // MON-063
            Assert.Equal("No internet connection", offline.Detail); // MON-063
            Assert.Equal("Offline", offline.Compact); // MON-129
            Assert.Equal("Network info, offline", offline.Spoken); // MON-112

            var s = new SystemSnapshot { NetName = "Wi-Fi", NetAddress = "192.168.1.5", PublicAddress = "203.0.113.7" };
            var local = Show("netinfo", s);
            Assert.Equal("192.168.1.5", local.Value); // MON-063 the local address
            Assert.Equal("Wi-Fi", local.Detail); // MON-063 MON-160 with Show public IP off, the connection's name
            Assert.Equal("192.168.1.5", local.Compact); // MON-162 off: no public address in the row, even if the reading has one
            Assert.Equal("Network info, Wi-Fi, local address 192.168.1.5", local.Spoken); // MON-112
            Assert.Equal(0, local.Level); // MON-103 network info never warns

            var on = new AppOptions { MonitorPublicIp = true };
            var pub = Show("netinfo", s, on);
            Assert.Equal("Public 203.0.113.7", pub.Detail); // MON-162
            Assert.Equal("192.168.1.5 · 203.0.113.7", pub.Compact); // MON-162 MON-129
            Assert.Equal("Network info, Wi-Fi, local address 192.168.1.5, public address 203.0.113.7", pub.Spoken); // MON-162

            var waiting = Show("netinfo", new SystemSnapshot { NetName = "Wi-Fi", NetAddress = "192.168.1.5" }, on);
            Assert.Equal("Public looking up…", waiting.Detail); // MON-162 MON-167
            Assert.Equal("192.168.1.5", waiting.Compact); // MON-162 the row waits for the address

            var failed = Show("netinfo", new SystemSnapshot { NetName = "Wi-Fi", NetAddress = "192.168.1.5", PublicAddressFailed = true }, on);
            Assert.Equal("Public unavailable", failed.Detail); // MON-162 MON-168
        }

        // ---------- Battery and clock ----------

        [Fact]
        public void Battery_tile()
        {
            var left = Show("battery", new SystemSnapshot { Battery = new BatterySample(64, false, false, 3 * 3600 + 12 * 60) });
            Assert.Equal("64%", left.Value); // MON-071
            Assert.Equal("3 h 12 min left", left.Detail); // MON-071 MON-072
            Assert.Equal(0.64, left.Fraction, 6); // MON-071 MON-092 the bar is the charge
            Assert.Equal("Battery, 64 percent, 3 h 12 min left", left.Spoken); // MON-112

            // MON-071 Charging comes first, then Plugged in, then the time left, then On battery
            Assert.Equal("Charging", Show("battery", new SystemSnapshot { Battery = new BatterySample(64, true, true, 600) }).Detail);
            Assert.Equal("Plugged in", Show("battery", new SystemSnapshot { Battery = new BatterySample(64, true, false, 600) }).Detail);
            Assert.Equal("On battery", Show("battery", new SystemSnapshot { Battery = new BatterySample(64, false, false, null) }).Detail);
            Assert.Equal("…", Show("battery", new SystemSnapshot()).Value); // MON-071 no battery reading, no change

            var low = Show("battery", new SystemSnapshot { Battery = new BatterySample(18, false, false, null) });
            Assert.True(low.Level == 1 && low.Spoken.EndsWith(", low"), "MON-102 MON-106 18% on battery is amber, low");
            var veryLow = Show("battery", new SystemSnapshot { Battery = new BatterySample(8, false, false, null) });
            Assert.True(veryLow.Level == 2 && veryLow.Spoken.EndsWith(", very low"), "MON-102 MON-106 8% on battery is red, very low");
            var plugged = Show("battery", new SystemSnapshot { Battery = new BatterySample(8, true, false, null) });
            Assert.True(plugged.Level == 0 && !plugged.Spoken.Contains("low"), "MON-102 never while plugged in, even when not charging");
        }

        [Fact]
        public void Clock_tile()
        {
            var before = DateTime.Now;
            var tile = Show("clock", new SystemSnapshot());
            var after = DateTime.Now;
            Assert.Contains(tile.Value, new[] { before.ToString("t"), after.ToString("t") }); // MON-073 the short time
            Assert.Contains(tile.Detail, new[] { $"{before:dddd}, {before:MMMM d}", $"{after:dddd}, {after:MMMM d}" }); // MON-073 "Thursday, December 3"
            Assert.Equal($"Clock, {tile.Value}, {tile.Detail}", tile.Spoken); // MON-112
            Assert.True(!tile.ShowsGraph && !tile.ShowsBar && tile.Graph.Count == 0 && tile.Level == 0, "MON-073 MON-103 no graph, never warns");
        }

        // ---------- Units ----------

        [Fact]
        public void Sizes_and_speeds()
        {
            Assert.Equal("3 GB", SystemMonitor.FormatBytes(3 * GB)); // MON-080 one decimal under 10, none needed here
            Assert.Equal("9.9 GB", SystemMonitor.FormatBytes(9.94 * GB)); // MON-080 one decimal under 10
            Assert.Equal("10 KB", SystemMonitor.FormatBytes(10 * 1024)); // MON-080 whole numbers from 10
            Assert.Equal("1023 B", SystemMonitor.FormatBytes(1023)); // MON-080 1024-based
            Assert.Equal("2 PB", SystemMonitor.FormatBytes(2.0 * 1024 * 1024 * 1024 * 1024 * 1024)); // MON-080 up to PB
            Assert.Equal("2048 PB", SystemMonitor.FormatBytes(2.0 * 1024 * 1024 * 1024 * 1024 * 1024 * 1024)); // MON-080 PB is the largest
            Assert.Equal("1.2 MB/s", SystemMonitor.FormatRate(1.2 * 1024 * 1024)); // MON-081 sizes per second
            Assert.Equal("999 bps", SystemMonitor.FormatRate(999 / 8.0, bits: true)); // MON-081 1000-based bits
            Assert.Equal("2 Tbps", SystemMonitor.FormatRate(2e12 / 8, bits: true)); // MON-081 up to Tbps
            Assert.Equal("0 B/s", SystemMonitor.FormatRate(-500)); // MON-081 a negative speed counts as 0
            Assert.Equal("0 bps", SystemMonitor.FormatRate(-500, bits: true)); // MON-081
        }

        // ---------- Graphs ----------

        [Fact]
        public void Graph_length_in_readings()
        {
            Assert.Equal(60, MonitorTile.DefaultCapacity); // MON-090 a tile not yet told keeps 60
            Assert.Equal(60, Tile("cpu").Capacity); // MON-090
            Assert.Equal(2, MonitorLayout.Capacity(1, 60)); // MON-090 at least 2
            Assert.Equal(600, MonitorLayout.Capacity(20, 1)); // MON-090 at most 600
            Assert.Equal(120, MonitorLayout.Capacity(2, 0)); // MON-090 an interval of 0 counts as 1 second
            var tile = Tile("cpu");
            tile.Capacity = 0;
            Assert.Equal(2, tile.Capacity); // MON-090 a graph keeps at least 2 readings
        }

        [Fact]
        public void Graph_scales()
        {
            // MON-093 a speed graph's top is at least 64 KB/s
            Assert.Equal(new[] { 0.5 }, MonitorTile.Scale(new[] { 32.0 * 1024 }, null));
            // MON-092 a percentage graph's top is fixed at 100, even when everything is low
            Assert.Equal(new[] { 0.1 }, MonitorTile.Scale(new[] { 10.0 }, 100));
            var bar = Tile("battery");
            bar.Fraction = 1.5;
            Assert.Equal(1, bar.Fraction); // MON-092 bars are filled between 0 and 1
            bar.Fraction = -0.2;
            Assert.Equal(0, bar.Fraction); // MON-092
        }

        // ---------- Warning colors ----------

        [Theory]
        [InlineData("cpu", 74.9, 0)]
        [InlineData("cpu", 75, 1)]
        [InlineData("gpu", 89.9, 1)]
        [InlineData("memory", 90, 2)]
        [InlineData("cores", 75, 1)]
        [InlineData("cores", 90, 2)]
        public void Busy_readings_turn_amber_from_75_and_red_from_90(string kind, double value, int expected)
        {
            Assert.Equal(expected, MonitorLayout.Level(kind, value)); // MON-100
        }

        [Theory]
        [InlineData(89.9, 0)]
        [InlineData(90, 1)]
        [InlineData(94.9, 1)]
        [InlineData(95, 2)]
        public void Drives_turn_amber_from_90_and_red_from_95_percent_used(double used, int expected)
        {
            Assert.Equal(expected, MonitorLayout.Level("disk", used)); // MON-101
        }

        [Theory]
        [InlineData(20.1, false, 0)]
        [InlineData(20, false, 1)]
        [InlineData(10.1, false, 1)]
        [InlineData(10, false, 2)]
        [InlineData(20, true, 0)]
        public void Battery_turns_amber_at_20_and_red_at_10_unless_plugged_in(double left, bool plugged, int expected)
        {
            Assert.Equal(expected, MonitorLayout.Level("battery", left, plugged)); // MON-102
        }

        [Fact]
        public void Some_readings_never_warn()
        {
            foreach (var kind in new[] { "network", "diskio", "netinfo", "clock" })
                Assert.True(MonitorLayout.Level(kind, 1e12) == 0 && MonitorLayout.Level(kind, 0) == 0, "MON-103 " + kind + " never warns");
        }

        [Fact]
        public void Warning_colors_are_on_by_default_and_can_be_turned_off()
        {
            Assert.True(new AppOptions().MonitorWarnColors, "MON-104 warning colors are on by default");
            var hot = new SystemSnapshot { CpuPercent = 95 };
            var on = Show("cpu", hot);
            Assert.True(on.Level == 2 && on.Spoken == "CPU, 95 percent, very high", "MON-104 MON-106 red, very high");
            Assert.True(Show("cpu", new SystemSnapshot { CpuPercent = 80 }).Spoken.EndsWith(", high"), "MON-106 amber reads high");
            var off = Show("cpu", hot, new AppOptions { MonitorWarnColors = false });
            Assert.True(off.Level == 0, "MON-104 turned off, no reading changes color");
            Assert.True(off.Spoken.EndsWith(", very high"), "MON-106 a screen reader still hears it with the colors off");

            // MON-104 a later calm reading clears the color again
            FenceWindow.UpdateTile(on, new SystemSnapshot { CpuPercent = 10 }, new AppOptions());
            Assert.Equal(0, on.Level);
        }

        // ---------- Tiles on a monitor ----------

        [Fact]
        public void Disk_tiles_show_only_for_drives_in_the_reading()
        {
            var c = new MonitorTileConfig { Kind = "disk", Drive = "C:" };
            var q = new MonitorTileConfig { Kind = "disk", Drive = "Q:" };
            var withC = new SystemSnapshot { Drives = new[] { new DriveSample("C:", "", 10, 5) } };
            Assert.True(FenceWindow.CanShow(c, withC), "MON-120 a drive in the reading shows");
            Assert.False(FenceWindow.CanShow(q, withC), "MON-120 a drive not in the reading is left off");
            Assert.True(FenceWindow.CanShow(q, new SystemSnapshot()), "MON-120 a reading without drives leaves disk tiles on");
            Assert.True(FenceWindow.CanShow(q, null), "MON-120 before the first reading disk tiles show");
            foreach (var kind in new[] { "cpu", "memory", "network", "netinfo", "clock" })
                Assert.True(FenceWindow.CanShow(new MonitorTileConfig { Kind = kind }, withC), "MON-120 MON-140 " + kind + " always shows");
        }

        [Fact]
        public void Kinds_this_PC_cant_give_are_left_off_and_marked()
        {
            foreach (var kind in new[] { MonitorMetrics.Gpu, MonitorMetrics.DiskIo })
            {
                bool original = Probed(kind);
                try
                {
                    SetAvailable(kind, false);
                    Assert.False(SystemMonitor.IsAvailable(kind), "MON-140 a kind the check found missing isn't available");
                    Assert.False(FenceWindow.CanShow(new MonitorTileConfig { Kind = kind }, null), "MON-120 MON-140 its tiles are left off");

                    var row = new MainWindow.MonitorTileRow(new MonitorTileConfig { Kind = kind }, 0, 1, null, (_, __) => { });
                    // MON-172 Settings marks it
                    Assert.Equal(MonitorMetrics.Description(kind) + " · not available on this PC", row.Details);

                    var items = Sta(() => FenceWindow.AddTileItems(new List<MonitorTileConfig>(), _ => { })
                        .Select(m => (Header: (string)m.Header, m.IsEnabled)).ToList());
                    var entry = items[Array.IndexOf(MonitorMetrics.All, kind)];
                    // MON-123 "<title> (not on this PC)", grayed out
                    Assert.Equal((MonitorMetrics.Title(kind) + " (not on this PC)", false), entry);

                    SetAvailable(kind, true);
                    Assert.True(SystemMonitor.IsAvailable(kind), "MON-140 found by the check: available");
                    Assert.True(FenceWindow.CanShow(new MonitorTileConfig { Kind = kind }, null), "MON-120 then its tiles show");
                }
                finally { SetAvailable(kind, original); }
            }

            foreach (var kind in new[] { "cpu", "memory", "disk", "network", "netinfo", "clock" })
                Assert.True(SystemMonitor.IsAvailable(kind), "MON-140 " + kind + " is always available");
            Assert.True(SystemMonitor.IsAvailable(MonitorMetrics.Cores), "MON-140 Windows gives each processor's times here");
        }

        /// <summary>Wait for the background check of <paramref name="kind"/> and return what it found.</summary>
        private static bool Probed(string kind)
        {
            SystemMonitor.IsAvailable(kind);
            var until = DateTime.UtcNow.AddSeconds(30);
            while (true)
            {
                lock (SystemMonitor.Available)
                    if (SystemMonitor.Available.TryGetValue(kind, out var known)) return known;
                if (DateTime.UtcNow > until) throw new TimeoutException("The counter check didn't finish.");
                Thread.Sleep(50);
            }
        }

        private static void SetAvailable(string kind, bool available)
        {
            lock (SystemMonitor.Available) SystemMonitor.Available[kind] = available;
        }

        private static T Sta<T>(Func<T> body)
        {
            T result = default!;
            Exception? error = null;
            var thread = new Thread(() => { try { result = body(); } catch (Exception e) { error = e; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null) throw new Exception("On the STA thread: " + error.Message, error);
            return result;
        }

        [Fact]
        public void Add_tile_lists_every_kind_and_grays_out_the_ones_already_there()
        {
            var drives = SystemMonitor.FixedDrives();
            var added = new List<MonitorTileConfig>();
            var tiles = new List<MonitorTileConfig> { new() { Kind = "cpu" }, new() { Kind = "clock" } };
            if (drives.Count > 0) tiles.Add(new() { Kind = "disk", Drive = drives[0].Name });

            var menu = Sta(() =>
            {
                var items = FenceWindow.AddTileItems(tiles, added.Add).ToList();
                var result = items.Select(m => new
                {
                    Header = (string)m.Header,
                    Tip = (string)m.ToolTip,
                    m.IsEnabled,
                    Subs = m.Items.OfType<MenuItem>().Select(s => ((string)s.Header, s.IsEnabled)).ToList()
                }).ToList();
                // Choosing Memory and the second drive (when there is one).
                items[2].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                if (drives.Count > 1) items[4].Items.OfType<MenuItem>().ElementAt(1).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                return result;
            });

            // MON-123 every kind, in order, with its description as tooltip
            Assert.Equal(MonitorMetrics.All.Select(MonitorMetrics.Description), menu.Select(m => m.Tip));
            Assert.Equal("CPU", menu[0].Header); // MON-123
            Assert.False(menu[0].IsEnabled, "MON-123 a kind already on the monitor is grayed out");
            Assert.False(menu[9].IsEnabled, "MON-123 the clock is already there too");
            Assert.True(menu[2].IsEnabled && menu[6].IsEnabled && menu[7].IsEnabled, "MON-123 the others can be added");

            // MON-123 Disk space: an entry per fixed drive, "<label> (C:)" or "C:"
            Assert.Equal(drives.Select(d => string.IsNullOrWhiteSpace(d.Label) ? d.Name : $"{d.Label} ({d.Name})"),
                         menu[4].Subs.Select(s => s.Item1));
            if (drives.Count > 0)
            {
                Assert.False(menu[4].Subs[0].IsEnabled, "MON-123 a drive that has a tile is grayed out");
                Assert.True(menu[4].Subs.Skip(1).All(s => s.IsEnabled), "MON-123 the other drives can be added");
                Assert.Equal(drives.Count > 1, menu[4].IsEnabled); // MON-123 grayed out when every drive has a tile
            }

            // MON-124 choosing one hands that tile over to be added
            Assert.Equal("memory", added[0].Kind);
            Assert.True(added[0].Drive == null && added[0].Graph, "MON-124 a new tile has its graph on");
            if (drives.Count > 1) Assert.Equal(("disk", drives[1].Name), (added[1].Kind, added[1].Drive)); // MON-124 a drive's tile

            // MON-123 every drive taken: Disk space itself is grayed out
            var all = drives.Select(d => new MonitorTileConfig { Kind = "disk", Drive = d.Name }).ToList();
            var diskEntry = Sta(() => FenceWindow.AddTileItems(all, _ => { }).ElementAt(4).IsEnabled);
            Assert.False(diskEntry, "MON-123 Disk space is grayed out when every drive has a tile");
        }

        [Fact]
        public void Settings_rows_describe_each_tile()
        {
            bool? set = null;
            var cpu = new MainWindow.MonitorTileRow(new MonitorTileConfig { Kind = "cpu" }, 0, 3, null, (_, on) => set = on);
            Assert.Equal("CPU", cpu.Title); // MON-172 the row shows the tile's name
            Assert.Equal("Processor usage", cpu.Details); // MON-172 and the kind's description
            Assert.Equal("Graph", cpu.GraphWord); // MON-173
            Assert.Equal("Show graph for CPU", cpu.GraphName); // MON-173
            Assert.Equal(Visibility.Visible, cpu.GraphVisibility); // MON-173
            Assert.Equal(Visibility.Hidden, cpu.UpVisibility); // MON-173 no up button on the first row
            Assert.Equal(Visibility.Visible, cpu.DownVisibility); // MON-173
            Assert.Equal(("Move CPU up", "Move CPU down", "Rename CPU", "Remove CPU"),
                         (cpu.MoveUpName, cpu.MoveDownName, cpu.RenameName, cpu.RemoveName)); // MON-173 the buttons' names

            cpu.Graph = true; // no change
            Assert.Null(set); // MON-173 the switch only acts on a change
            cpu.Graph = false;
            Assert.Equal(false, set); // MON-173 MON-174 the switch turns the graph off

            var renamed = new MainWindow.MonitorTileRow(new MonitorTileConfig { Kind = "cpu", Label = "Rig" }, 1, 3, null, (_, __) => { });
            Assert.Equal("Rig", renamed.Title); // MON-172
            Assert.Equal("CPU · Processor usage", renamed.Details); // MON-172 the kind's title when renamed
            Assert.True(renamed.UpVisibility == Visibility.Visible && renamed.DownVisibility == Visibility.Visible, "MON-173 a middle row moves both ways");

            var disk = new MainWindow.MonitorTileRow(new MonitorTileConfig { Kind = "disk", Drive = "D:" }, 2, 3, "Games", (_, __) => { });
            Assert.Equal("Games (D:)", disk.Title); // MON-172 named like the tile
            Assert.Equal("Bar", disk.GraphWord); // MON-173 Bar for disk space
            Assert.Equal("Show bar for Games (D:)", disk.GraphName); // MON-173
            Assert.Equal(Visibility.Hidden, disk.DownVisibility); // MON-173 no down button on the last row

            var clock = new MainWindow.MonitorTileRow(new MonitorTileConfig { Kind = "clock" }, 0, 1, null, (_, __) => { });
            Assert.Equal(Visibility.Collapsed, clock.GraphVisibility); // MON-173 no switch for the clock
            Assert.Equal(Visibility.Collapsed,
                         new MainWindow.MonitorTileRow(new MonitorTileConfig { Kind = "netinfo" }, 0, 1, null, (_, __) => { }).GraphVisibility); // MON-173
            Assert.Equal("Bar", new MainWindow.MonitorTileRow(new MonitorTileConfig { Kind = "battery" }, 0, 1, null, (_, __) => { }).GraphWord); // MON-173
        }

        [Fact]
        public void A_list_row_without_a_detail_still_says_how_to_open_it()
        {
            var tile = Tile("clock");
            Assert.Equal("Double-click for more details", tile.RowToolTip); // MON-129
            tile.Detail = "Thursday, December 3";
            Assert.Equal("Thursday, December 3" + Environment.NewLine + "Double-click for more details", tile.RowToolTip); // MON-129
        }

        // ---------- When monitors read ----------

        [Fact]
        public void Update_interval_and_graph_length()
        {
            var o = new AppOptions();
            Assert.Equal(2, o.MonitorIntervalSeconds); // MON-150 2 seconds by default
            Assert.Equal(2, o.MonitorHistoryMinutes); // MON-151 2 minutes by default
            try
            {
                SystemMonitor.SetInterval(0);
                Assert.Equal(TimeSpan.FromSeconds(1), SystemMonitor.Interval); // MON-150 at least 1 second
                SystemMonitor.SetInterval(600);
                Assert.Equal(TimeSpan.FromSeconds(10), SystemMonitor.Interval); // MON-150 at most 10
                SystemMonitor.SetInterval(30);
                Assert.Equal(TimeSpan.FromSeconds(10), SystemMonitor.Interval); // MON-150 a hand-edited 30 is 10 too
                SystemMonitor.SetInterval(5);
                Assert.Equal(TimeSpan.FromSeconds(5), SystemMonitor.Interval); // MON-150

                var viewer = new object();
                SystemMonitor.SetViewing(viewer, new[] { "clock" });
                SystemMonitor.SetViewing(viewer, null);
                SystemMonitor.SetInterval(10);
                Assert.Equal(TimeSpan.FromSeconds(10), SystemMonitor._timer!.Interval); // MON-150 a new interval applies at once
            }
            finally { SystemMonitor.SetInterval(2); }
        }

        [Fact]
        public void A_reading_reads_only_what_tiles_show()
        {
            var cpuOnly = SystemMonitor.Read(new HashSet<string> { "cpu" }, default);
            Assert.True(cpuOnly.MemoryTotal == 0 && cpuOnly.MemoryUsed == 0, "MON-152 memory not read");
            Assert.True(cpuOnly.Drives.Count == 0 && cpuOnly.Battery == null && cpuOnly.CoreLoads.Count == 0, "MON-152 drives, battery, cores not read");
            Assert.True(cpuOnly.NetName == null && cpuOnly.NetAddress == null && cpuOnly.NetDownBytesPerSec == 0, "MON-152 network not read");
            Assert.True(cpuOnly.GpuPercent == null && cpuOnly.DiskReadBytesPerSec == null, "MON-152 counters not read");

            var some = SystemMonitor.Read(new HashSet<string> { "memory", "disk" }, default);
            Assert.True(some.MemoryTotal > 0 && some.MemoryUsed <= some.MemoryTotal, "MON-152 MON-044 memory read when shown");
            Assert.Equal(SystemMonitor.FixedDrives().Select(d => d.Name), some.Drives.Select(d => d.Name)); // MON-152 drives read when shown
            Assert.Equal(0, some.CpuPercent); // MON-152 the CPU isn't
        }

        [Fact]
        public void Readings_run_only_while_some_monitor_reads_and_the_PC_is_unlocked()
        {
            var a = new object();
            var b = new object();
            int read = 0;
            void OnRead(SystemSnapshot _) => Interlocked.Increment(ref read);
            void OnSkip() => Interlocked.Increment(ref read);
            try
            {
                SpinUntil(() => !SystemMonitor._busy);
                SystemMonitor.Sampled += OnRead;
                SystemMonitor.Skipped += OnSkip; // a fullscreen app in front skips the reading instead
                SystemMonitor.SetViewing(a, new[] { "cpu" });
                Assert.True(SpinUntil(() => Volatile.Read(ref read) > 0), "MON-155 starting, readings begin with one straight away");
                SystemMonitor.SetViewing(b, new[] { "memory", "cpu" });
                Assert.True(SystemMonitor._needs.SetEquals(new[] { "cpu", "memory" }), "MON-152 the kinds every monitor shows");
                Assert.True(SystemMonitor._timer!.IsEnabled, "MON-155 readings run while a monitor reads");

                SystemMonitor.SetViewing(b, null);
                Assert.True(SystemMonitor._needs.SetEquals(new[] { "cpu" }), "MON-152 a monitor that stops reading takes its kinds along");
                Assert.False(SystemMonitor.Viewers.ContainsKey(b));

                SystemMonitor._locked = true;
                SystemMonitor.UpdateTimer();
                Assert.False(SystemMonitor._timer.IsEnabled, "MON-155 nothing is read while the PC is locked");
                SystemMonitor._locked = false;
                SystemMonitor.UpdateTimer();
                Assert.True(SystemMonitor._timer.IsEnabled, "MON-155 unlocked, readings start again");

                SystemMonitor.SetViewing(a, null);
                Assert.False(SystemMonitor._timer.IsEnabled, "MON-155 no monitor reading, no readings");
                Assert.Empty(SystemMonitor._needs);
            }
            finally
            {
                SystemMonitor.Sampled -= OnRead;
                SystemMonitor.Skipped -= OnSkip;
                SystemMonitor._locked = false;
                SystemMonitor.SetViewing(a, null);
                SystemMonitor.SetViewing(b, null);
            }
        }

        [Fact]
        public void A_kind_a_monitor_starts_showing_is_read_straight_away()
        {
            var viewer = new object();
            var got = new List<SystemSnapshot>();
            void OnSampled(SystemSnapshot s) { lock (got) got.Add(s); }
            try
            {
                SystemMonitor.SetViewing(viewer, new[] { "cpu" });
                Assert.True(SpinUntil(() => !SystemMonitor._busy), "the first reading didn't finish");
                SystemMonitor.Sampled += OnSampled;
                SystemMonitor.SetViewing(viewer, new[] { "cpu" }); // nothing new: no extra reading
                Thread.Sleep(300);
                lock (got) Assert.Empty(got); // MON-156 only a new kind triggers a reading

                SystemMonitor.SetViewing(viewer, new[] { "cpu", "memory" });
                Assert.True(SpinUntil(() => { lock (got) return got.Any(s => s.MemoryTotal > 0); }),
                            "MON-156 a newly shown kind gets its first reading straight away");
            }
            finally
            {
                SystemMonitor.Sampled -= OnSampled;
                SystemMonitor.SetViewing(viewer, null);
                SpinUntil(() => !SystemMonitor._busy);
            }
        }

        [Fact]
        public void While_Explorer_is_asked_about_a_fullscreen_app_a_reading_counts_as_running()
        {
            var viewer = new object();
            var got = new List<SystemSnapshot>();
            void OnSampled(SystemSnapshot s) { lock (got) got.Add(s); }
            using var answer = new ManualResetEventSlim();
            SpinUntil(() => !SystemMonitor._busy);
            var asked = DesktopHelper.Explorer.TryRun(() => answer.Wait(4000)); // Explorer takes its time
            try
            {
                SystemMonitor.Sampled += OnSampled;
                SystemMonitor.SetViewing(viewer, new[] { "cpu" });
                Assert.True(SystemMonitor._busy, "DESK-018 the reading waits for Explorer's answer, so no other one starts");
                SystemMonitor.SetViewing(viewer, new[] { "cpu", "memory" });
                Thread.Sleep(200);
                lock (got) Assert.Empty(got); // DESK-018 nor past it

                answer.Set();
                Assert.True(SpinUntil(() => { lock (got) return got.Count > 0; }), "DESK-018 it goes on with the answer");
                Assert.True(SpinUntil(() => !SystemMonitor._busy));
                // MON-156 the kind added meanwhile is in that one reading: no second one right behind it
                lock (got) Assert.True(Assert.Single(got).MemoryTotal > 0);
            }
            finally
            {
                answer.Set();
                asked.Wait();
                SystemMonitor.Sampled -= OnSampled;
                SystemMonitor.SetViewing(viewer, null);
                SpinUntil(() => !SystemMonitor._busy);
            }
        }

        [Fact]
        public void A_reading_changes_only_the_tiles_of_the_kinds_it_read()
        {
            var o = new AppOptions();
            var cpuOnly = SystemMonitor.Read(new HashSet<string> { "cpu" }, default);
            Assert.True(cpuOnly.Kinds != null && cpuOnly.Kinds.SequenceEqual(new[] { "cpu" }), "MON-158 a reading says which kinds it read");

            var memory = Tile("memory");
            var netinfo = Tile("netinfo");
            var cpu = Tile("cpu");
            foreach (var t in new[] { memory, netinfo, cpu }) FenceWindow.ApplyReading(t, cpuOnly, null, o);
            Assert.Equal("…", memory.Value); // MON-158 Memory wasn't read: not "0%"
            Assert.Equal("", memory.Detail); // MON-158 nor "0 B of 0 B"
            Assert.True(memory.Graph.Count == 0, "MON-158 no made-up 0 in the Memory graph");
            Assert.Equal("…", netinfo.Value); // MON-158 Network info wasn't read: not "Offline"
            Assert.NotEqual("…", cpu.Value); // MON-158 the CPU was read
            Assert.Single(cpu.Graph); // MON-158

            var disk = Tile("disk", "C:");
            var drives = new SystemSnapshot { Kinds = new[] { "disk" }, Drives = new[] { new DriveSample("C:", "Windows", (long)(100 * GB), (long)(40 * GB)) } };
            FenceWindow.ApplyReading(disk, drives, null, o);
            Assert.Equal("Windows (C:)", disk.Label);
            FenceWindow.ApplyReading(disk, cpuOnly, null, o);
            Assert.Equal("Windows (C:)", disk.Label); // MON-158 a reading without drives keeps the volume name
            Assert.Equal("40 GB free", disk.Value); // MON-158 and the value

            var clock = Tile("clock");
            FenceWindow.ApplyReading(clock, cpuOnly, null, o);
            Assert.NotEqual("…", clock.Value); // MON-158 the clock needs no reading

            FenceWindow.ApplyReading(memory, new SystemSnapshot { MemoryUsed = 4 * GB, MemoryTotal = 16 * GB }, null, o);
            Assert.Equal("25%", memory.Value); // MON-158 made-up readings count as every kind

            // Rolled up, only the graph kinds that were read change.
            var both = new SystemSnapshot { Kinds = new[] { "memory", "netinfo" }, MemoryUsed = 8 * GB, MemoryTotal = 16 * GB, NetAddress = "10.0.0.2", NetName = "Wi-Fi" };
            var rolledNet = Tile("netinfo");
            var rolledMemory = Tile("memory");
            FenceWindow.ApplyReading(rolledNet, both, new[] { "memory" }, o);
            FenceWindow.ApplyReading(rolledMemory, both, new[] { "memory" }, o);
            Assert.Equal("…", rolledNet.Value); // MON-154 rolled up, a tile without a graph keeps its value
            Assert.Equal("50%", rolledMemory.Value); // MON-154 the graph tile takes the reading
        }

        [Fact]
        public void A_monitor_that_appears_while_readings_run_gets_its_kinds_read_straight_away()
        {
            var a = new object();
            var b = new object();
            var got = new List<SystemSnapshot>();
            void OnSampled(SystemSnapshot s) { lock (got) got.Add(s); }
            try
            {
                SystemMonitor.SetInterval(10); // so the next interval can't stand in for the reading under test
                SpinUntil(() => !SystemMonitor._busy);
                SystemMonitor.SetViewing(a, new[] { "cpu" });
                Assert.True(SpinUntil(() => !SystemMonitor._busy), "the first reading didn't finish");
                SystemMonitor.Sampled += OnSampled;
                SystemMonitor.SetViewing(b, new[] { "memory" }); // a second monitor appears
                Assert.True(SpinUntil(() => { lock (got) return got.Any(s => s.MemoryTotal > 0); }, 5000),
                            "MON-156 a monitor that appears while readings run gets its kinds read straight away");
            }
            finally
            {
                SystemMonitor.Sampled -= OnSampled;
                SystemMonitor.SetViewing(a, null);
                SystemMonitor.SetViewing(b, null);
                SystemMonitor.SetInterval(2);
                SpinUntil(() => !SystemMonitor._busy);
            }
        }

        [Fact]
        public void A_kind_shown_while_a_reading_runs_is_read_right_after_it()
        {
            var viewer = new object();
            var got = new List<SystemSnapshot>();
            void OnSampled(SystemSnapshot s) { lock (got) got.Add(s); }
            try
            {
                SystemMonitor.SetInterval(10); // so the next interval can't stand in for the reading under test
                SpinUntil(() => !SystemMonitor._busy);
                SystemMonitor.Sampled += OnSampled;
                SystemMonitor.SetViewing(viewer, new[] { "cpu" }); // readings start with one, still running now
                SystemMonitor.SetViewing(viewer, new[] { "cpu", "memory" });
                Assert.True(SpinUntil(() => { lock (got) return got.Any(s => s.MemoryTotal > 0); }, 5000),
                            "MON-156 a kind shown while a reading runs is read as soon as it ends");
            }
            finally
            {
                SystemMonitor.Sampled -= OnSampled;
                SystemMonitor.SetViewing(viewer, null);
                SystemMonitor.SetInterval(2);
                SpinUntil(() => !SystemMonitor._busy);
            }
        }

        private static bool SpinUntil(Func<bool> condition, int ms = 15000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(ms);
            while (!condition())
            {
                if (DateTime.UtcNow > until) return false;
                Thread.Sleep(20);
            }
            return true;
        }

        [Fact]
        public void Counters_get_15_seconds_before_they_are_given_up()
        {
            Assert.Equal(TimeSpan.FromSeconds(15), SystemMonitor.Pdh.Timeout); // MON-141

            var worker = new SerialWorker("test", TimeSpan.FromMilliseconds(200));
            var stuck = new ManualResetEventSlim();
            var first = worker.TryRun(() => { stuck.Wait(); return 1; }).Result;
            Assert.False(first.Done, "MON-141 a call that takes too long gives no reading");
            bool ran = false;
            var later = worker.TryRun(() => { ran = true; return 2; }).Result;
            Assert.True(worker.Stalled && !later.Done, "MON-141 after that the counters aren't read any more");
            stuck.Set();
            Thread.Sleep(100);
            Assert.False(ran, "MON-141 nothing more is queued behind the stuck call");
        }

        // ---------- Public IP (a fake service: no network) ----------

        private sealed class FakeService : HttpMessageHandler
        {
            public readonly List<Uri?> Asked = new();
            public Func<Task<string>> Answer = () => Task.FromResult("203.0.113.7\n");

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
            {
                lock (Asked) Asked.Add(request.RequestUri);
                await Task.Delay(10); // an answer takes a moment, as over the network
                var body = await Answer();
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
            }

            public int Count { get { lock (Asked) return Asked.Count; } }
        }

        private static FakeService UseFake()
        {
            SpinUntil(() => !SystemMonitor._publicIpBusy);
            SystemMonitor.PublicIpEnabled = false; // forgets everything
            var fake = new FakeService();
            SystemMonitor._publicIpHttp = new HttpClient(fake);
            return fake;
        }

        private static void Done()
        {
            SpinUntil(() => !SystemMonitor._publicIpBusy);
            SystemMonitor.PublicIpEnabled = false;
            SystemMonitor._publicIpHttp = null;
        }

        private static bool LookedUp() => SpinUntil(() => !SystemMonitor._publicIpBusy, 5000);

        [Fact]
        public void Public_ip_is_off_by_default_and_asks_nothing_then()
        {
            Assert.False(new AppOptions().MonitorPublicIp, "MON-160 off by default");
            var fake = UseFake();
            try
            {
                Assert.Equal(((string?)null, false), SystemMonitor.PublicIp("192.168.1.5")); // MON-160 nothing to show
                Assert.Equal(0, fake.Count); // MON-160 nothing asked
            }
            finally { Done(); }
        }

        [Fact]
        public void Public_ip_service_timeout_and_user_agent()
        {
            Assert.Equal("https://ipv4.icanhazip.com/", SystemMonitor.PublicIpService); // MON-163
            using var client = SystemMonitor.CreatePublicIpClient(); // built, never sent
            Assert.Equal(TimeSpan.FromSeconds(10), client.Timeout); // MON-163 a 10-second timeout
            Assert.Equal("Pickets/" + UpdateService.CurrentVersion.ToString(3), client.DefaultRequestHeaders.UserAgent.ToString()); // MON-163
            Assert.Equal(TimeSpan.FromMinutes(15), SystemMonitor.PublicIpRefresh); // MON-164 15 minutes

            var fake = UseFake();
            try
            {
                SystemMonitor.PublicIpEnabled = true;
                SystemMonitor.PublicIp("192.168.1.5");
                Assert.True(LookedUp());
                Assert.Equal(new Uri(SystemMonitor.PublicIpService), fake.Asked.Single()); // MON-163 the service asked
            }
            finally { Done(); }
        }

        [Fact]
        public void Public_ip_is_asked_once_per_connection_never_offline_and_never_twice_at_a_time()
        {
            var fake = UseFake();
            var answer = new TaskCompletionSource<string>();
            fake.Answer = () => answer.Task;
            try
            {
                SystemMonitor.PublicIpEnabled = true;
                Assert.Equal(((string?)null, false), SystemMonitor.PublicIp(null)); // MON-164 offline: nothing to show
                Assert.Equal(0, fake.Count); // MON-164 never asked while offline

                Assert.Equal(((string?)null, false), SystemMonitor.PublicIp("192.168.1.5")); // MON-162 looking up
                Assert.Equal(1, fake.Count); // MON-164 asked for a connection without an answer
                SystemMonitor.PublicIp("10.0.0.8");
                Assert.Equal(1, fake.Count); // MON-164 never while a lookup is still running

                answer.SetResult("203.0.113.7\n");
                Assert.True(LookedUp());
                Assert.Equal(("203.0.113.7", false), SystemMonitor.PublicIp("192.168.1.5")); // MON-162 the answer shows
                Assert.Equal(1, fake.Count); // MON-164 not again for the same connection within 15 minutes

                fake.Answer = () => Task.FromResult("198.51.100.2");
                Assert.Equal(((string?)null, false), SystemMonitor.PublicIp("10.0.0.8")); // MON-167 a new network: looking up, not the old address
                Assert.Equal(2, fake.Count); // MON-164 asked again on a new connection
                Assert.True(LookedUp());
                Assert.Equal(("198.51.100.2", false), SystemMonitor.PublicIp("10.0.0.8")); // MON-167
                Assert.Equal(((string?)null, false), SystemMonitor.PublicIp(null)); // MON-167 offline shows none
            }
            finally { answer.TrySetResult(""); Done(); }
        }

        [Fact]
        public void Public_ip_is_asked_only_while_a_network_info_tile_reads()
        {
            var fake = UseFake();
            try
            {
                SystemMonitor.PublicIpEnabled = true;
                var net = SystemMonitor.Read(new HashSet<string> { "network" }, default);
                Thread.Sleep(200);
                Assert.True(fake.Count == 0 && net.PublicAddress == null, "MON-164 not asked without a Network info tile");

                var info = SystemMonitor.Read(new HashSet<string> { "netinfo" }, default);
                Assert.True(LookedUp());
                Assert.Equal(info.NetAddress == null ? 0 : 1, fake.Count); // MON-164 asked for a Network info tile that is online
            }
            finally { Done(); }
        }

        [Fact]
        public void Turning_public_ip_off_forgets_the_answer()
        {
            var fake = UseFake();
            var waiting = new TaskCompletionSource<string>();
            try
            {
                SystemMonitor.PublicIpEnabled = true;
                SystemMonitor.PublicIp("192.168.1.5");
                Assert.True(LookedUp());
                Assert.Equal(("203.0.113.7", false), SystemMonitor.PublicIp("192.168.1.5"));

                SystemMonitor.PublicIpEnabled = false;
                Assert.Equal(((string?)null, false), SystemMonitor.PublicIp("192.168.1.5")); // MON-165 off: nothing shown
                SystemMonitor.PublicIpEnabled = true;
                Assert.Equal(((string?)null, false), SystemMonitor.PublicIp("192.168.1.5")); // MON-165 the old answer is forgotten
                Assert.Equal(2, fake.Count); // MON-165 turned on again, it asks at once
                Assert.True(LookedUp());

                // An answer that arrives after it was turned off is dropped.
                var late = new TaskCompletionSource<string>();
                fake.Answer = () => late.Task;
                SystemMonitor.PublicIpEnabled = false;
                SystemMonitor.PublicIpEnabled = true;
                SystemMonitor.PublicIp("192.168.1.5");
                SystemMonitor.PublicIpEnabled = false;
                late.SetResult("203.0.113.9");
                Assert.True(LookedUp());
                SystemMonitor.PublicIpEnabled = true;
                fake.Answer = () => waiting.Task; // keeps the next lookup waiting
                Assert.Equal(((string?)null, false), SystemMonitor.PublicIp("192.168.1.5")); // MON-165 the late answer was dropped
            }
            finally { waiting.TrySetResult(""); Done(); }
        }

        [Fact]
        public void A_failed_lookup_shows_unavailable_but_a_failed_recheck_keeps_the_address()
        {
            var fake = UseFake();
            try
            {
                SystemMonitor.PublicIpEnabled = true;
                fake.Answer = () => Task.FromResult("<html>error</html>");
                SystemMonitor.PublicIp("192.168.1.5");
                Assert.True(LookedUp());
                Assert.Equal(((string?)null, true), SystemMonitor.PublicIp("192.168.1.5")); // MON-166 MON-168 not an address: unavailable

                fake.Answer = () => Task.FromException<string>(new HttpRequestException("offline"));
                SystemMonitor.PublicIp("10.0.0.8");
                Assert.True(LookedUp());
                Assert.Equal(((string?)null, true), SystemMonitor.PublicIp("10.0.0.8")); // MON-168 a failed lookup on a new connection

                fake.Answer = () => Task.FromResult("203.0.113.7");
                SystemMonitor.LookUpPublicIp("10.0.0.8").Wait();
                Assert.Equal(("203.0.113.7", false), SystemMonitor.PublicIp("10.0.0.8"));
                fake.Answer = () => Task.FromResult("123"); // shorthand, not a real answer
                SystemMonitor.LookUpPublicIp("10.0.0.8").Wait();
                Assert.Equal(("203.0.113.7", false), SystemMonitor.PublicIp("10.0.0.8")); // MON-168 a failed re-check keeps the address
            }
            finally { Done(); }
        }

        // ---------- Screenshots ----------

        [Fact]
        public void Made_up_readings_replace_the_PCs()
        {
            var got = new List<SystemSnapshot>();
            void OnSampled(SystemSnapshot s) => got.Add(s);
            var first = new SystemSnapshot { CpuPercent = 10 };
            var second = new SystemSnapshot { CpuPercent = 20 };
            var viewer = new object();
            SystemMonitor.Sampled += OnSampled;
            try
            {
                SystemMonitor.SetViewing(viewer, new[] { "cpu" });
                SpinUntil(() => !SystemMonitor._busy);
                got.Clear();
                SystemMonitor.ShowFixed(new[] { first, second });
                Assert.Equal(new[] { first, second }, got); // MON-190 shown oldest first
                Assert.Same(second, SystemMonitor.Latest); // MON-190
                Assert.False(SystemMonitor._timer!.IsEnabled, "MON-190 nothing on the PC is read any more");
                SystemMonitor.SetViewing(new object(), new[] { "memory" });
                Assert.False(SystemMonitor._timer.IsEnabled, "MON-190 not even for a monitor that starts reading");
                Assert.True(MonitorMetrics.All.All(SystemMonitor.IsAvailable), "MON-190 every kind counts as available");
            }
            finally
            {
                SystemMonitor.Sampled -= OnSampled;
                SystemMonitor._fixed = false;
                foreach (var v in SystemMonitor.Viewers.Keys.ToList()) SystemMonitor.SetViewing(v, null);
            }
        }
    }

    public class MonitorSettingsTextSpecTests
    {
        [Fact]
        public void The_add_a_tile_hint_reads_in_American_English()
        {
            var main = Fences.ShippedXaml.Load(@"Pickets\MainWindow.xaml");
            Assert.True(main.Descendants().Any(e => (string?)e.Attribute("Text") == "Readings this PC can't give are grayed out. You can also right-click a tile on the monitor."),
                        "MON-177 the Add a tile row's hint");
        }
    }
}
