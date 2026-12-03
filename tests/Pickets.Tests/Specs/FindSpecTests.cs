using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Pickets.Services;
using System.Threading;
using Xunit;

namespace Pickets.Tests.ItemFindSpecs
{
    /// <summary>Offline checks for docs/specs/find.md (FIND-): default shortcuts and Quick Look's
    /// details line.</summary>
    public class FindSpecTests : IDisposable
    {
        private readonly string _dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "PicketsFindSpec-" + Guid.NewGuid().ToString("N"))).FullName;

        public void Dispose()
        {
            try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
        }

        private static T InUs<T>(Func<T> f)
        {
            var old = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");
            try { return f(); }
            finally { Thread.CurrentThread.CurrentCulture = old; }
        }

        /// <summary>The size part of Quick Look's details for a file of <paramref name="bytes"/> bytes.</summary>
        private string QuickLookSize(long bytes)
        {
            var file = Path.Combine(_dir, $"size-{bytes}.bin");
            using (var fs = File.Create(file)) fs.SetLength(bytes);
            return InUs(() => QuickLookWindow.Details(file)).Split(" · ")[1];
        }

        [Fact]
        public void The_default_shortcuts_are_ctrl_alt_f_and_ctrl_alt_space()
        {
            // FIND-001 search
            Assert.Equal("Ctrl+Alt+F", new AppOptions().SearchHotkey);
            // FIND-040 fences in front
            Assert.Equal("Ctrl+Alt+Space", new AppOptions().FrontHotkey);
        }

        [Fact]
        public void Quick_look_details_say_type_size_date_and_folder()
        {
            var file = Path.Combine(_dir, "notes.txt");
            File.WriteAllText(file, "0123456789");
            var when = new DateTime(2026, 3, 3, 14, 41, 0);
            File.SetLastWriteTime(file, when);
            // FIND-022 a file: type, size, modified date and time, folder
            Assert.Equal($"TXT file · 10 bytes · modified Mar 3, 2026 2:41 PM · {_dir}", InUs(() => QuickLookWindow.Details(file)));

            var bare = Path.Combine(_dir, "README");
            File.WriteAllText(bare, "x");
            File.SetLastWriteTime(bare, when);
            // FIND-022 no extension reads "File"
            Assert.Equal($"File · 1 byte · modified Mar 3, 2026 2:41 PM · {_dir}", InUs(() => QuickLookWindow.Details(bare)));

            var folder = Directory.CreateDirectory(Path.Combine(_dir, "Sub")).FullName;
            Directory.SetLastWriteTime(folder, when);
            // FIND-022 a folder: modified and its parent folder
            Assert.Equal($"Folder · modified Mar 3, 2026 2:41 PM · {_dir}", InUs(() => QuickLookWindow.Details(folder)));

            // FIND-022 special items
            Assert.Equal("Windows item", QuickLookWindow.Details("shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}"));
        }

        [Theory]
        [InlineData(1L)]
        [InlineData(1023L)]
        [InlineData(2047L)]
        [InlineData(3L << 19)]
        [InlineData(1L << 20)]
        public void Quick_look_and_tooltips_show_sizes_as_list_view_does(long bytes) =>
            // FIND-022 Quick Look (and the tooltip, which shows the same details) read sizes as list view does
            Assert.Equal(InUs(() => ItemDetails.Size(bytes)), QuickLookSize(bytes));
    }
}
