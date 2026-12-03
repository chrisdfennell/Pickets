using System.Collections.Generic;
using System.Linq;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests
{
    public class MonitorLayoutTests
    {
        private static readonly string[] Drives = { "C:", "D:" };

        private static string[] Kinds(FenceModel m) => m.Tiles!.Select(t => t.Kind + t.Drive).ToArray();

        [Fact]
        public void A_monitor_from_1_13_showing_everything_gets_the_same_tiles()
        {
            var m = new FenceModel { IsMonitor = true };
            // MON-020 a 1.13 monitor gets tiles
            Assert.True(MonitorLayout.Normalize(m, Drives));
            // MON-021 Metrics null: all five, disk space per fixed drive
            Assert.Equal(new[] { "cpu", "memory", "diskC:", "diskD:", "network", "battery" }, Kinds(m));
            Assert.Null(m.Metrics);
        }

        [Fact]
        public void A_monitor_from_1_13_keeps_only_its_chosen_readings_in_the_usual_order()
        {
            var m = new FenceModel { IsMonitor = true, Metrics = new() { "network", "cpu" } };
            MonitorLayout.Normalize(m, Drives);
            // MON-020 the readings it showed, in the usual order
            Assert.Equal(new[] { "cpu", "network" }, Kinds(m));
            Assert.Null(m.Metrics);
        }

        [Fact]
        public void Tiles_and_other_fences_are_left_alone()
        {
            var tiles = new List<MonitorTileConfig> { new() { Kind = MonitorMetrics.Clock } };
            var monitor = new FenceModel { IsMonitor = true, Tiles = tiles };
            // MON-022 a monitor with tiles is left alone
            Assert.False(MonitorLayout.Normalize(monitor, Drives));
            Assert.Same(tiles, monitor.Tiles);

            var fence = new FenceModel();
            // MON-022 a fence that isn't a monitor is left alone
            Assert.False(MonitorLayout.Normalize(fence, Drives));
            Assert.Null(fence.Tiles);
        }

        [Fact]
        public void New_monitors_start_with_cpu_memory_gpu_each_drive_network_and_battery()
        {
            Assert.Equal(new[] { "cpu", "memory", "gpu", "diskC:", "diskD:", "network", "battery" },
                         // MON-010 the tiles of a new monitor
                         MonitorLayout.Defaults(Drives).Select(t => t.Kind + t.Drive));
        }

        [Fact]
        public void Tiles_are_named_by_the_user_or_by_what_they_show()
        {
            // MON-030 the kind's title
            Assert.Equal("CPU", MonitorLayout.Label(new MonitorTileConfig { Kind = "cpu" }));
            // MON-030 the user's name, trimmed
            Assert.Equal("Rig", MonitorLayout.Label(new MonitorTileConfig { Kind = "cpu", Label = "  Rig " }));
            var disk = new MonitorTileConfig { Kind = "disk", Drive = "D:" };
            // MON-030 "Disk D:" without a volume label
            Assert.Equal("Disk D:", MonitorLayout.Label(disk));
            // MON-030 "<volume label> (D:)"
            Assert.Equal("Games (D:)", MonitorLayout.Label(disk, "Games"));
        }

        [Theory]
        [InlineData("cpu", 50, false, 0)]
        [InlineData("cpu", 80, false, 1)]
        [InlineData("gpu", 95, false, 2)]
        [InlineData("memory", 90, false, 2)]
        [InlineData("disk", 89, false, 0)]
        [InlineData("disk", 92, false, 1)]
        [InlineData("disk", 97, false, 2)]
        [InlineData("battery", 50, false, 0)]
        [InlineData("battery", 18, false, 1)]
        [InlineData("battery", 8, false, 2)]
        [InlineData("battery", 8, true, 0)]
        [InlineData("network", 100, false, 0)]
        public void Warning_levels(string kind, double value, bool charging, int expected)
        {
            // MON-100 MON-101 MON-102 MON-103 warning levels
            Assert.Equal(expected, MonitorLayout.Level(kind, value, charging));
        }

        [Theory]
        [InlineData(2, 2, 60)]
        [InlineData(5, 1, 300)]
        [InlineData(1, 10, 6)]
        [InlineData(10, 1, 600)]
        public void Graphs_keep_the_graph_length_divided_by_the_interval(int minutes, int seconds, int expected)
        {
            // MON-090 graph length divided by the interval, at most 600
            Assert.Equal(expected, MonitorLayout.Capacity(minutes, seconds));
        }

        [Fact]
        public void Gpu_usage_is_the_busiest_engine_summed_over_apps()
        {
            var values = new[]
            {
                ("pid_100_luid_0x0_0xD1C2_phys_0_eng_0_engtype_3D", 20.0),
                ("pid_200_luid_0x0_0xD1C2_phys_0_eng_0_engtype_3D", 15.0),
                ("pid_100_luid_0x0_0xD1C2_phys_0_eng_3_engtype_VideoDecode", 30.0),
                ("pid_300_luid_0x0_0xD1C2_phys_0_eng_1_engtype_Copy", 2.0),
            };
            // MON-045 each engine summed over apps, the busiest wins
            Assert.Equal(35, SystemMonitor.GpuPercent(values), 3);
            // MON-045 0 with no engines
            Assert.Equal(0, SystemMonitor.GpuPercent(System.Array.Empty<(string, double)>()));
            // MON-045 kept within 0 to 100
            Assert.Equal(100, SystemMonitor.GpuPercent(new[] { ("pid_1_luid_a_eng_0", 70.0), ("pid_2_luid_a_eng_0", 60.0) }));
        }

        [Fact]
        public void Core_loads_are_each_cores_busy_share_in_core_order()
        {
            // Kernel time includes idle time; each core had 100 elapsed.
            var before = new[]
            {
                new SystemMonitor.CpuTimes(Idle: 0, Kernel: 0, User: 0),
                new SystemMonitor.CpuTimes(Idle: 500, Kernel: 600, User: 100),
                new SystemMonitor.CpuTimes(Idle: 10, Kernel: 10, User: 0),
            };
            var after = new[]
            {
                new SystemMonitor.CpuTimes(Idle: 0, Kernel: 50, User: 50),     // flat out
                new SystemMonitor.CpuTimes(Idle: 590, Kernel: 690, User: 110), // 10% busy
                new SystemMonitor.CpuTimes(Idle: 110, Kernel: 110, User: 0),   // idle
            };
            // MON-042 each core's busy share, in core order
            Assert.Equal(new[] { 100.0, 10, 0 }, SystemMonitor.CoreLoads(before, after));
        }

        [Fact]
        public void Core_loads_are_empty_when_the_number_of_cores_changed()
        {
            var one = new[] { new SystemMonitor.CpuTimes(0, 0, 0) };
            var two = new[] { new SystemMonitor.CpuTimes(0, 10, 0), new SystemMonitor.CpuTimes(0, 10, 0) };
            // MON-042 empty when the number of cores changed
            Assert.Empty(SystemMonitor.CoreLoads(one, two));
        }

        [Theory]
        [InlineData(0, "0 bps")]
        [InlineData(125, "1 Kbps")]
        [InlineData(1_250_000, "10 Mbps")]
        [InlineData(187_500_000, "1.5 Gbps")]
        public void Speeds_can_be_shown_in_bits(double bytesPerSec, string expected)
        {
            // MON-081 speeds in bits, 1000-based
            Assert.Equal(expected, SystemMonitor.FormatRate(bytesPerSec, bits: true).Replace(',', '.'));
            // MON-081 sizes per second
            Assert.EndsWith("/s", SystemMonitor.FormatRate(bytesPerSec));
        }

        [Fact]
        public void List_rows_show_the_value_unless_a_reading_sets_its_own_and_tooltips_carry_the_detail()
        {
            var cpu = new MonitorTile("cpu", "cpu", "CPU") { Value = "37%", Detail = "Up 2 h" };
            // MON-129 a list row shows the value
            Assert.Equal("37%", cpu.Compact);
            // MON-129 the row's tooltip is the detail line
            Assert.StartsWith("Up 2 h", cpu.RowToolTip);

            var net = new MonitorTile("network", "network", "Network") { Value = "↓ 2 MB/s", Detail = "↑ 300 KB/s" };
            net.Compact = net.Value + "  " + net.Detail;
            net.Value = "↓ 3 MB/s"; // a later reading without a new compact line keeps the last one
            // MON-129 a kind with its own one-line reading keeps it
            Assert.Equal("↓ 2 MB/s  ↑ 300 KB/s", net.Compact);
        }

        [Fact]
        public void A_tile_without_its_graph_shows_no_graph_bar_or_bars()
        {
            var cpu = new MonitorTile(new MonitorTileConfig { Kind = "cpu", Graph = false }, "cpu", "CPU");
            // MON-097 a tile with its graph off shows no graph, bar or bars
            Assert.False(cpu.ShowsGraph || cpu.ShowsBar || cpu.ShowsBars);
            // MON-003 CPU cores: a bar per core
            Assert.True(new MonitorTile("cores", "cores", "Cores").ShowsBars);
            // MON-003 Battery: a fill bar
            Assert.True(new MonitorTile("battery", "battery", "Battery").ShowsBar);
            // MON-003 Clock: no graph
            Assert.False(new MonitorTile("clock", "clock", "Clock").ShowsGraph);
        }
    }
}
