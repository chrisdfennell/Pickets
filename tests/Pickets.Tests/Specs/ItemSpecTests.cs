using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.ItemFindSpecs
{
    /// <summary>Offline checks for docs/specs/items.md (ITEM-): labels, sort defaults, icons and
    /// thumbnails, shortcuts, details and the bits of Close all that don't need running apps.</summary>
    public class ItemSpecTests : IDisposable
    {
        private readonly string _dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "PicketsItemSpec-" + Guid.NewGuid().ToString("N"))).FullName;

        public void Dispose()
        {
            try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
        }

        private string Write(string name, string text = "x")
        {
            var p = Path.Combine(_dir, name);
            File.WriteAllText(p, text);
            return p;
        }

        internal static T Sta<T>(Func<T> f)
        {
            T result = default!;
            Exception? error = null;
            var t = new Thread(() => { try { result = f(); } catch (Exception e) { error = e; } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            Assert.True(t.Join(TimeSpan.FromSeconds(60)), "The shell call didn't finish.");
            if (error != null) throw new Exception("On the STA thread: " + error.Message, error);
            return result;
        }

        internal static byte[] Pixels(ImageSource? image)
        {
            Assert.NotNull(image);
            var src = new FormatConvertedBitmap((BitmapSource)image!, PixelFormats.Bgra32, null, 0);
            var bytes = new byte[src.PixelWidth * src.PixelHeight * 4];
            src.CopyPixels(bytes, src.PixelWidth * 4, 0);
            return bytes;
        }

        internal static void WritePng(string path, int size = 64)
        {
            var px = new byte[size * size * 4];
            for (int i = 0; i < px.Length; i += 4) { px[i] = 200; px[i + 1] = 40; px[i + 2] = 40; px[i + 3] = 255; }
            var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, px, size * 4);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using var fs = File.Create(path);
            enc.Save(fs);
        }

        private static string Label(string path) =>
            (string)typeof(FenceWindow).GetMethod("LabelFor", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, new object[] { path })!;

        private const string ThisPc = "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";

        // ----- Labels -----
        [Fact]
        public void Tile_labels_are_desktop_names_and_hide_extensions_only_when_asked()
        {
            var old = FenceWindow.Options;
            try
            {
                var folder = Directory.CreateDirectory(Path.Combine(_dir, "Archive.2024")).FullName;
                FenceWindow.Options = new AppOptions();
                Assert.False(new AppOptions().HideFileExtensions, "ITEM-003 Hide file extensions is off by default");
                Assert.True(Label(Path.Combine(_dir, "Budget.xlsx")) == "Budget.xlsx", "ITEM-002 a file shows its full name");
                Assert.True(Label(Path.Combine(_dir, "Code.lnk")) == "Code", "ITEM-002 a .lnk shortcut hides its extension");
                Assert.True(Label(Path.Combine(_dir, "Site.URL")) == "Site", "ITEM-002 a .url shortcut hides its extension");
                Assert.True(Label(folder) == "Archive.2024", "ITEM-002 a folder shows its name");
                Assert.True(Label(ThisPc) == "This PC", "ITEM-002 a special item shows its Windows name");

                FenceWindow.Options = new AppOptions { HideFileExtensions = true };
                Assert.True(Label(Path.Combine(_dir, "Budget.xlsx")) == "Budget", "ITEM-003 with Hide file extensions a file loses its extension");
                Assert.True(Label(folder) == "Archive.2024", "ITEM-003 folders keep their full name");
                Assert.True(Label(ThisPc) == "This PC", "ITEM-003 special items keep their name");
            }
            finally { FenceWindow.Options = old; }
        }

        [Fact]
        public void A_fence_sorts_by_name_unless_told_otherwise()
        {
            // ITEM-010 Name is the default sort
            Assert.Equal(FenceSort.Name, new FenceModel().Sort);
            // ITEM-010 the five sort options, in the menu's order
            Assert.Equal(new[] { "Name", "Type", "DateModified", "Size", "Manual" }, Enum.GetNames(typeof(FenceSort)));
        }

        [Fact]
        public void Undo_steps_for_moves_say_how_many_and_where()
        {
            // ITEM-051 one item
            Assert.Equal("Move 1 item to “Apps”", FenceWindow.MoveDescription(1, "“Apps”"));
            // ITEM-051 several
            Assert.Equal("Move 3 items to “Apps”", FenceWindow.MoveDescription(3, "“Apps”"));
        }

        // ----- Open -----
        [Fact]
        public void Opening_a_missing_item_does_nothing()
        {
            var missing = Path.Combine(_dir, "gone", "nothing-here.txt");
            var error = Record.Exception(() => FenceWindow.LaunchPath(missing));
            Assert.True(error == null, "ITEM-102 opening a missing item throws nothing and shows no error");
        }

        // ----- Close all -----
        [Fact]
        public void Close_all_matches_programs_by_full_path_with_environment_variables_expanded()
        {
            string windir = Environment.GetEnvironmentVariable("SystemRoot")!;
            var apps = AppCloser.Match(new[] { @"%SystemRoot%\notepad.exe", @"C:\Tools\Idle.exe" }, _ => null,
                                       new[] { (new IntPtr(7), Path.Combine(windir, "NOTEPAD.EXE")) });
            Assert.True(apps.Count == 1 && apps[0].Windows.Single() == new IntPtr(7),
                        "ITEM-105 a tile's program path matches the running program ignoring case, with %SystemRoot% expanded; idle programs are left out");
            Assert.True(apps[0].Name == "notepad.exe", "ITEM-105 the entry is named after the tile");
        }

        [Fact]
        public void Explorer_is_never_closed_even_by_its_own_path()
        {
            Assert.True(AppCloser.ExeForTile(@"C:\Windows\EXPLORER.EXE", _ => null) == null, "ITEM-104 explorer.exe is never an app to close");
            Assert.True(AppCloser.ExeForTile("   ", _ => null) == null, "ITEM-104 a blank tile is no app");
        }

        // ----- Details -----
        [Fact]
        public void List_details_come_from_the_file_on_disk()
        {
            var file = Write("a.txt", new string('x', 3000));
            var folder = Directory.CreateDirectory(Path.Combine(_dir, "Sub")).FullName;
            Assert.True(ItemDetails.For(file).StartsWith("3 KB · "), "ITEM-121 a file shows its size and date");
            Assert.True(!ItemDetails.For(folder).Contains("KB") && ItemDetails.For(folder).Length > 0, "ITEM-121 a folder shows only its date");
            Assert.True(ItemDetails.For(Path.Combine(_dir, "missing.txt")) == "", "ITEM-121 a missing item shows nothing");
            Assert.True(ItemDetails.For(ThisPc) == "", "ITEM-121 a special item shows nothing");
        }

        [Fact]
        public void Small_files_round_to_at_least_one_KB_and_big_ones_keep_one_decimal()
        {
            // ITEM-122 whole KB, at least 1
            Assert.Equal("1 KB", ItemDetails.Size(1025));
            // ITEM-122 KB rounds to the nearest whole number
            Assert.Equal("2 KB", ItemDetails.Size(1536));
            // ITEM-122 MB below 1 GB, at most one decimal
            Assert.Equal("1023.9 MB", ItemDetails.Size(1024L * 1024 * 1024 - 100 * 1024).Replace(",", "."));
            // ITEM-122 GB from 1 GB
            Assert.Equal("1.5 GB", ItemDetails.Size(1536L * 1024 * 1024).Replace(",", "."));
        }

        // ----- Thumbnails and icons -----
        [Theory]
        [InlineData("a.jpg", true)]
        [InlineData("a.JPEG", true)]
        [InlineData("a.png", true)]
        [InlineData("a.gif", true)]
        [InlineData("a.bmp", true)]
        [InlineData("a.webp", true)]
        [InlineData("a.tif", true)]
        [InlineData("a.tiff", true)]
        [InlineData("a.heic", true)]
        [InlineData("a.heif", true)]
        [InlineData("a.ico", true)]
        [InlineData("a.svg", true)]
        [InlineData("a.mp4", true)]
        [InlineData("a.mov", true)]
        [InlineData("a.m4v", true)]
        [InlineData("a.mkv", true)]
        [InlineData("a.avi", true)]
        [InlineData("a.wmv", true)]
        [InlineData("a.webm", true)]
        [InlineData("a.txt", false)]
        [InlineData("a.mp3", false)]
        [InlineData("a.pdf", false)]
        [InlineData("Folder", false)]
        [InlineData("shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", false)]
        public void Pictures_and_videos_get_thumbnails(string path, bool preview)
        {
            Assert.True(ShellThumbnail.HasPreview(path) == preview, $"ITEM-130 {path} gets a thumbnail: {preview}");
        }

        [Fact]
        public void Thumbnails_are_on_by_default()
        {
            Assert.True(new AppOptions().ShowThumbnails, "ITEM-130 Show thumbnails is on by default");
        }

        [Fact]
        public void A_picture_has_a_thumbnail_and_a_text_file_has_none()
        {
            var png = Path.Combine(_dir, "red.png");
            WritePng(png);
            var txt = Write("notes.txt");
            Assert.True(Sta(() => ShellThumbnail.Get(png, 96) != null), "ITEM-130 a picture gets Windows' thumbnail");
            Assert.True(Sta(() => ShellThumbnail.Get(txt, 96) == null), "ITEM-131 a file without a thumbnail gets none, not its icon");
        }

        [Fact]
        public void Files_folders_missing_files_and_special_items_get_icons()
        {
            var file = Write("notes.txt");
            Assert.True(Sta(() => IconHelper.GetImageSourceForPath(file) != null), "ITEM-132 a file gets its icon");
            Assert.True(Sta(() => IconHelper.GetImageSourceForPath(_dir) != null), "ITEM-132 a folder gets its icon");
            Assert.True(Sta(() => IconHelper.GetImageSourceForPath(Path.Combine(_dir, "not-there.docx")) != null), "ITEM-132 a missing file gets its type's icon");
            Assert.True(Sta(() => IconHelper.GetImageSourceForPath(ThisPc) != null), "ITEM-132 a special item gets its own icon");
            Assert.True(Sta(() => IconHelper.GetImageSourceForPath("") == null), "ITEM-132 an empty path gets none");
        }

        [Fact]
        public void A_shortcut_shows_the_icon_stored_in_it_even_with_environment_variables()
        {
            var target = Write("notes.txt");
            var withVar = Path.Combine(_dir, "var.lnk");
            var expanded = Path.Combine(_dir, "expanded.lnk");
            var plain = Path.Combine(_dir, "plain.lnk");
            var (a, b, c, t) = Sta(() =>
            {
                ShellLink.CreateShortcut(withVar, target, iconPath: @"%SystemRoot%\System32\shell32.dll", iconIndex: 3);
                ShellLink.CreateShortcut(expanded, target, iconPath: Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\shell32.dll"), iconIndex: 3);
                ShellLink.CreateShortcut(plain, target);
                return (Pixels(IconHelper.GetImageSourceForPath(withVar)), Pixels(IconHelper.GetImageSourceForPath(expanded)),
                        Pixels(IconHelper.GetImageSourceForPath(plain)), Pixels(IconHelper.GetImageSourceForPath(target)));
            });
            Assert.True(a.SequenceEqual(b), "ITEM-133 the stored icon is used, with %SystemRoot% expanded");
            Assert.True(!a.SequenceEqual(t), "ITEM-133 the stored icon wins over the target's");
            Assert.True(c.SequenceEqual(t), "ITEM-133 without a stored icon the shortcut shows its target's icon");
            var extract = typeof(IconHelper).GetMethod("ExtractIconFromFile", BindingFlags.NonPublic | BindingFlags.Static)!;
            Assert.True(Sta(() => extract.Invoke(null, new object[] { @"%SystemRoot%\System32\shell32.dll", 3, true }) != null),
                        "ITEM-133 an icon path with environment variables (as some shortcuts store it) is expanded");
        }

        [Fact]
        public void Shortcuts_pointing_at_each_other_get_an_icon()
        {
            var a = Path.Combine(_dir, "a.lnk");
            var b = Path.Combine(_dir, "b.lnk");
            var real = Write("real.txt");
            bool hasIcon = Sta(() =>
            {
                ShellLink.CreateShortcut(b, real);
                ShellLink.CreateShortcut(a, b);
                ShellLink.CreateShortcut(b, a);
                return IconHelper.GetImageSourceForPath(a) != null;
            });
            Assert.True(hasIcon, "ITEM-134 shortcuts that point at each other still get an icon");
        }

        // ----- Shortcuts Pickets makes -----
        [Fact]
        public void Shortcuts_store_their_target_and_shell_items_store_the_item()
        {
            var target = Write("tool.txt");
            var link = Path.Combine(_dir, "Tool.lnk");
            var pc = Path.Combine(_dir, "PC.lnk");
            var (read, readPc) = Sta(() =>
            {
                ShellLink.CreateShortcut(link, target, args: "--fast", workingDir: _dir);
                ShellLink.CreateShortcut(pc, "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");
                return (ShellLink.GetShortcutTarget(link), ShellLink.GetShortcutTarget(pc));
            });
            Assert.True(string.Equals(read, target, StringComparison.OrdinalIgnoreCase), "ITEM-142 a shortcut to a file stores the file");
            Assert.True(File.Exists(pc) && readPc == null, "ITEM-142 a shortcut to a shell item is saved and has no file target");
        }

        [Fact]
        public void A_dropped_folder_gets_a_shortcut_with_its_whole_name()
        {
            string Folder(string name) => Directory.CreateDirectory(Path.Combine(_dir, name)).FullName;
            // ITEM-046 a folder's whole name, dots included
            Assert.Equal("Project.Alpha.lnk", FenceWindow.ShortcutNameFor(Folder("Project.Alpha")));
            // ITEM-046 a version-like folder name
            Assert.Equal("v1.2.lnk", FenceWindow.ShortcutNameFor(Folder("v1.2")));
            // ITEM-046 a dot in the middle of a folder name
            Assert.Equal("Node.js apps.lnk", FenceWindow.ShortcutNameFor(Folder("Node.js apps")));
            // ITEM-046 a file loses its extension, as before
            Assert.Equal("Report.lnk", FenceWindow.ShortcutNameFor(Write("Report.pdf")));
        }

        [Fact]
        public void System_shortcuts_are_added_to_a_folder_once()
        {
            var folder = Directory.CreateDirectory(Path.Combine(_dir, "Portal")).FullName;
            var user = Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            int first = Sta(() => SystemShortcuts.AddToFolder(folder));
            Assert.True(first == 5, "ITEM-141 five shortcuts are added");
            foreach (var name in new[] { "This PC.lnk", "Control Panel.lnk", "Network.lnk", "Recycle Bin.lnk", user + ".lnk" })
                Assert.True(File.Exists(Path.Combine(folder, name)), "ITEM-141 " + name + " is created");
            Assert.True(Sta(() => ShellLink.GetShortcutTarget(Path.Combine(folder, user + ".lnk"))) is string home &&
                        string.Equals(home, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), StringComparison.OrdinalIgnoreCase),
                        "ITEM-141 the user's shortcut points at the home folder");
            File.Delete(Path.Combine(folder, "Network.lnk"));
            Assert.True(Sta(() => SystemShortcuts.AddToFolder(folder)) == 1, "ITEM-141 shortcuts that already exist are skipped");
            Assert.True(Sta(() => SystemShortcuts.TryAddToFolder(folder, out var said) && said == "Added 0 system shortcut(s)."),
                        "ITEM-141 it says how many it added");
        }

        [Fact]
        public void System_shortcuts_never_create_a_missing_folder()
        {
            var gone = Path.Combine(_dir, "Unplugged", "Portal");
            string said = "";
            bool ok = Sta(() => SystemShortcuts.TryAddToFolder(gone, out said));
            Assert.False(Directory.Exists(gone) || Directory.Exists(Path.Combine(_dir, "Unplugged")), "PORTAL-024 the missing folder is never created");
            Assert.False(ok, "PORTAL-024 nothing is added");
            // PORTAL-024 what it says
            Assert.Equal("This folder can't be reached, so no shortcuts were added.", said);
            Assert.ThrowsAny<IOException>(() => SystemShortcuts.AddToFolder(gone)); // PORTAL-024 the folder isn't made on the way either
            Assert.False(Directory.Exists(gone), "PORTAL-024 the missing folder is still missing");
        }

        [Fact]
        public void System_shortcuts_that_cannot_be_written_say_why()
        {
            var locked = Directory.CreateDirectory(Path.Combine(_dir, "Locked"));
            var me = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
            var deny = new System.Security.AccessControl.FileSystemAccessRule(me,
                System.Security.AccessControl.FileSystemRights.CreateFiles | System.Security.AccessControl.FileSystemRights.WriteData,
                System.Security.AccessControl.AccessControlType.Deny);
            var acl = locked.GetAccessControl();
            acl.AddAccessRule(deny);
            locked.SetAccessControl(acl);
            try
            {
                string said = "";
                bool ok = Sta(() => SystemShortcuts.TryAddToFolder(locked.FullName, out said));
                Assert.False(ok, "PORTAL-024 shortcuts that can't be written are not added");
                Assert.True(said.StartsWith("The system shortcuts couldn't be added.\n\n", StringComparison.Ordinal) && said.Length > 45,
                            "PORTAL-024 it says they couldn't be added, and the reason: " + said);
            }
            finally
            {
                acl.RemoveAccessRule(deny);
                locked.SetAccessControl(acl);
            }
        }

        // ----- Recycle Bin -----
        [Fact]
        public void Deleting_an_item_that_is_already_gone_counts_as_deleted()
        {
            Assert.True(RecycleBin.Send(Path.Combine(_dir, "already-gone.txt")), "ITEM-093 an item that is already gone counts as deleted");
        }
    }
}
