using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests
{
    public class SystemMonitorTests
    {
        [Fact]
        public void Cpu_percent_is_the_busy_share_of_elapsed_time()
        {
            // Kernel time includes idle time: 100 elapsed (60 kernel + 40 user), 25 of it idle.
            var before = new SystemMonitor.CpuTimes(Idle: 1000, Kernel: 5000, User: 3000);
            var after = new SystemMonitor.CpuTimes(Idle: 1025, Kernel: 5060, User: 3040);
            // MON-040 busy share = (kernel + user - idle) / (kernel + user)
            Assert.Equal(75, SystemMonitor.CpuPercent(before, after), 3);
        }

        [Fact]
        public void Cpu_percent_is_zero_when_no_time_passed_or_counters_went_backwards()
        {
            var t = new SystemMonitor.CpuTimes(10, 20, 30);
            // MON-040 0 when no time passed
            Assert.Equal(0, SystemMonitor.CpuPercent(t, t));
            // MON-040 0 when the idle time went backwards
            Assert.Equal(0, SystemMonitor.CpuPercent(t, new SystemMonitor.CpuTimes(5, 40, 40)));
        }

        [Fact]
        public void Network_rates_skip_adapters_that_came_or_went_or_reset()
        {
            var before = new Dictionary<string, (long, long)>
            {
                ["wifi"] = (1_000, 500),
                ["vpn"] = (9_000_000, 9_000_000),  // reset below: counters went backwards
                ["gone"] = (5, 5),
            };
            var after = new Dictionary<string, (long, long)>
            {
                ["wifi"] = (5_000, 1_500),
                ["vpn"] = (10, 10),
                ["new"] = (7_000_000, 7_000_000),
            };
            var (down, up) = SystemMonitor.NetworkRates(before, after, seconds: 2);
            // MON-060 adapters that came, went or reset are left out
            Assert.Equal(2_000, down);
            // MON-060
            Assert.Equal(500, up);
            // MON-060 no time between readings: 0
            Assert.Equal((0.0, 0.0), SystemMonitor.NetworkRates(before, after, seconds: 0));
        }

        [Theory]
        [InlineData(0, "0 B")]
        [InlineData(512, "512 B")]
        [InlineData(1536, "1.5 KB")]
        [InlineData(15 * 1024, "15 KB")]
        [InlineData(250 * 1024 * 1024, "250 MB")]
        [InlineData(16L * 1024 * 1024 * 1024, "16 GB")]
        public void Bytes_are_shown_like_Explorer(long bytes, string expected)
        {
            // MON-080 sizes like Explorer
            Assert.Equal(expected, SystemMonitor.FormatBytes(bytes).Replace(',', '.'));
        }

        [Theory]
        [InlineData(30, "less than a minute")]
        [InlineData(45 * 60, "45 min")]
        [InlineData(2 * 3600, "2 h")]
        [InlineData(3 * 3600 + 12 * 60, "3 h 12 min")]
        public void Battery_time_reads_naturally(int seconds, string expected)
        {
            // MON-072 battery time
            Assert.Equal(expected, SystemMonitor.FormatDuration(seconds));
        }

        [Fact]
        public void Percent_graphs_scale_to_a_fixed_top()
        {
            // MON-092 percentage graphs have a fixed top of 100
            Assert.Equal(new[] { 0.0, 0.5, 1.0 }, MonitorTile.Scale(new[] { 0.0, 50, 150 }, 100));
        }

        [Fact]
        public void Speed_graphs_scale_to_the_peak_but_a_quiet_line_stays_low()
        {
            var busy = MonitorTile.Scale(new[] { 1_000_000.0, 2_000_000 }, null);
            // MON-093 speed graphs scale to their largest reading
            Assert.Equal(new[] { 0.5, 1.0 }, busy);

            var quiet = MonitorTile.Scale(new[] { 100.0, 200 }, null);
            // MON-093 at least 64 KB/s, so a quiet line stays near the bottom
            Assert.True(quiet.All(v => v < 0.01));
        }

        [Fact]
        public void Skipped_readings_leave_a_gap_that_doesnt_skew_the_scale()
        {
            var tile = new MonitorTile(MonitorMetrics.Network, MonitorMetrics.Network, "Network");
            tile.PushGap(); // nothing drawn yet: no gap to leave
            // MON-094 a graph with nothing drawn yet gets no gap
            Assert.Empty(tile.Graph);

            tile.Push(1_000_000, null);
            tile.PushGap();
            tile.Push(2_000_000, null);
            Assert.Equal(3, tile.Graph.Count);
            // MON-094 a gap doesn't count toward the scale
            Assert.Equal(0.5, tile.Graph[0]);
            // MON-094 a skipped reading leaves a gap
            Assert.True(double.IsNaN(tile.Graph[1]));
            Assert.Equal(1.0, tile.Graph[2]);
        }

        [Fact]
        public void A_tile_keeps_only_recent_history()
        {
            var tile = new MonitorTile(MonitorMetrics.Cpu, MonitorMetrics.Cpu, "CPU");
            for (int i = 0; i < MonitorTile.DefaultCapacity + 25; i++) tile.Push(i % 100, 100);
            // MON-090 a graph keeps its length in readings
            Assert.Equal(MonitorTile.DefaultCapacity, tile.Graph.Count);
            tile.Capacity = 10; // a shorter graph length drops the oldest readings
            // MON-091 a shorter graph length drops the oldest readings
            Assert.Equal(10, tile.Graph.Count);
            // MON-003 CPU draws a line graph
            Assert.True(tile.ShowsGraph);
            // MON-003 Disk space a fill bar
            Assert.True(new MonitorTile(MonitorMetrics.Disk, "disk:C:", "C:").ShowsBar);
        }

        [Fact]
        public void Monitors_are_saved_with_their_readings_but_hold_no_desktop_items()
        {
            var m = new FenceModel { Name = "System", IsMonitor = true, Metrics = new() { "cpu", "network" } };
            // MON-180 a monitor holds no desktop items
            Assert.False(m.HoldsDesktopItems);
            Assert.True(new FenceModel().HoldsDesktopItems);
            Assert.False(new FenceModel { IsPortal = true }.HoldsDesktopItems);

            var json = JsonSerializer.Serialize(m);
            // MON-180 config.json says so only through IsMonitor
            Assert.DoesNotContain(nameof(FenceModel.HoldsDesktopItems), json);
            var back = JsonSerializer.Deserialize<FenceModel>(json)!;
            // MON-185 IsMonitor loads back
            Assert.True(back.IsMonitor);
            // MON-185 Metrics from 1.13 loads back
            Assert.Equal(new[] { "cpu", "network" }, back.Metrics);
        }

        [Fact]
        public void Repair_leaves_a_monitor_alone_even_when_it_shares_a_fence_name()
        {
            var fence = new FenceModel { Name = "System", ItemPaths = new() { @"C:\Users\me\Desktop\a.txt" } };
            var monitor = new FenceModel { Name = "System", IsMonitor = true };
            var fences = new List<FenceModel> { fence, monitor };

            // MON-181 repair leaves a monitor alone
            Assert.False(FenceRepair.Repair(fences, "Desktop"));
            Assert.Equal(2, fences.Count);
            // MON-181 even one with the same name as a fence
            Assert.Empty(monitor.ItemPaths);
        }
    }
}
