using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>Global shortcuts: defaults, how they're written and read back, registering them,
    /// how Settings flags a problem, and the F1 keyboard help (docs/specs/shortcuts.md).</summary>
    public class ShortcutSpecTests
    {
        // Combinations nobody uses, so registering them can't clash with the user's real Pickets.
        private const string Rare1 = "Ctrl+Alt+Shift+F24", Rare2 = "Ctrl+Alt+Shift+F23", Rare3 = "Ctrl+Alt+Shift+F22";

        [Fact]
        public void The_four_shortcuts_and_their_defaults()
        {
            var o = new AppOptions();
            // KEY-001 hide or show all fences
            Assert.Equal("Ctrl+Alt+H", o.ToggleFencesHotkey);
            // KEY-001 search every fence
            Assert.Equal("Ctrl+Alt+F", o.SearchHotkey);
            // KEY-001 fences in front of your windows
            Assert.Equal("Ctrl+Alt+Space", o.FrontHotkey);
            // KEY-001 next desktop profile
            Assert.Equal("Ctrl+Alt+P", o.ProfileHotkey);
            Assert.True(o.GlobalHotkeys, "KEY-001 global shortcuts are on by default");
            foreach (var text in new[] { o.ToggleFencesHotkey, o.SearchHotkey, o.FrontHotkey, o.ProfileHotkey })
                Assert.True(HotkeyText.TryParse(text, out _, out _), "KEY-001 every default can be registered: " + text);
        }

        [Fact]
        public void Modifiers_are_written_in_a_fixed_order_then_the_key()
        {
            // KEY-010 Ctrl, Alt, Shift, Win, then the key
            Assert.Equal("Ctrl+Alt+Shift+F", HotkeyText.Format(ModifierKeys.Shift | ModifierKeys.Alt | ModifierKeys.Control, Key.F));
            // KEY-010 Win comes last
            Assert.Equal("Ctrl+Shift+Win+K", HotkeyText.Format(ModifierKeys.Windows | ModifierKeys.Shift | ModifierKeys.Control, Key.K));
            // KEY-010 a single modifier
            Assert.Equal("Alt+F5", HotkeyText.Format(ModifierKeys.Alt, Key.F5));
        }

        [Fact]
        public void Digits_tilde_and_other_keys_are_written_by_name()
        {
            // KEY-011 digits as the digit
            Assert.Equal("Ctrl+Alt+1", HotkeyText.Format(ModifierKeys.Control | ModifierKeys.Alt, Key.D1));
            // KEY-011 zero too
            Assert.Equal("Ctrl+0", HotkeyText.Format(ModifierKeys.Control, Key.D0));
            // KEY-011 the key left of 1
            Assert.Equal("Ctrl+Alt+OemTilde", HotkeyText.Format(ModifierKeys.Control | ModifierKeys.Alt, Key.Oem3));
            // KEY-011 other keys by their WPF name
            Assert.Equal("Ctrl+Alt+Space", HotkeyText.Format(ModifierKeys.Control | ModifierKeys.Alt, Key.Space));
            // KEY-011 other keys by their WPF name
            Assert.Equal("Win+Home", HotkeyText.Format(ModifierKeys.Windows, Key.Home));
            // KEY-011 other keys by their WPF name
            Assert.Equal("Ctrl+OemPlus", HotkeyText.Format(ModifierKeys.Control, Key.OemPlus));
        }

        [Fact]
        public void A_press_needs_Ctrl_Alt_or_Win_and_a_real_key()
        {
            Assert.True(HotkeyText.Format(ModifierKeys.None, Key.F) == null, "KEY-012 no modifier is no shortcut");
            Assert.True(HotkeyText.Format(ModifierKeys.Shift, Key.F) == null, "KEY-012 Shift alone is no shortcut");
            foreach (var modifierKey in new[] { Key.LeftCtrl, Key.RightCtrl, Key.LeftAlt, Key.RightAlt, Key.LeftShift,
                                                 Key.RightShift, Key.LWin, Key.RWin, Key.System, Key.None })
                Assert.True(HotkeyText.Format(ModifierKeys.Control | ModifierKeys.Alt, modifierKey) == null,
                            "KEY-012 a modifier key on its own isn't a shortcut yet: " + modifierKey);
            Assert.True(HotkeyText.Format(ModifierKeys.Windows | ModifierKeys.Shift, Key.S) != null, "KEY-012 Win counts");
            Assert.True(HotkeyText.Format(ModifierKeys.Alt, Key.S) != null, "KEY-012 Alt counts");
            Assert.True(HotkeyText.Format(ModifierKeys.Control, Key.S) != null, "KEY-012 Ctrl counts");
        }

        [Fact]
        public void Reading_a_shortcut_back_is_forgiving_about_case_spaces_and_digits()
        {
            Assert.True(HotkeyText.TryParse(" ctrl + alt + f ", out var m1, out var k1), "KEY-013 case and spaces are ignored");
            Assert.True(HotkeyText.TryParse("Ctrl+Alt+F", out var m2, out var k2), "KEY-013 the normal form reads");
            Assert.True(m1 == m2 && k1 == k2, "KEY-013 both read the same");
            Assert.True(HotkeyText.TryParse("Ctrl+Alt+1", out _, out var d1), "KEY-013 a digit as 1");
            Assert.True(HotkeyText.TryParse("Ctrl+Alt+D1", out _, out var dd1), "KEY-013 a digit as D1");
            Assert.True(d1 == dd1 && d1 == 0x31, "KEY-013 1 and D1 are the same key");
            Assert.True(HotkeyText.TryParse("Ctrl+Alt+OemTilde", out _, out _), "KEY-013 what Format writes reads back");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("F")]
        [InlineData("Ctrl")]
        [InlineData("Hyper+F")]
        [InlineData("Ctrl+Alt+NoSuchKey")]
        [InlineData("Ctrl+Alt+None")]
        [InlineData("Shift+F")]
        [InlineData("Ctrl+Alt+Shift")]
        public void Text_that_is_no_shortcut_is_refused(string? text)
        {
            Assert.False(HotkeyText.TryParse(text, out _, out _), "KEY-013 not a shortcut: " + text);
        }

        [Fact]
        public void Modifiers_and_keys_become_what_RegisterHotKey_takes()
        {
            Assert.True(HotkeyText.TryParse("Alt+F", out var alt, out var f));
            // KEY-014 Alt is 0x1, F is 0x46
            Assert.Equal((0x1u, 0x46u), (alt, f));
            Assert.True(HotkeyText.TryParse("Ctrl+Space", out var ctrl, out var space));
            // KEY-014 Ctrl is 0x2, Space is 0x20
            Assert.Equal((0x2u, 0x20u), (ctrl, space));
            Assert.True(HotkeyText.TryParse("Shift+Win+1", out var shiftWin, out var one));
            // KEY-014 Shift is 0x4, Win 0x8, 1 is 0x31
            Assert.Equal((0x4u | 0x8u, 0x31u), (shiftWin, one));
            Assert.True(HotkeyText.TryParse("Ctrl+Alt+Shift+Win+F24", out var all, out var f24));
            // KEY-014 every flag at once
            Assert.Equal((0xFu, 0x87u), (all, f24));
        }

        [Fact]
        public void Shortcuts_in_running_text_never_wrap()
        {
            // KEY-015 a word joiner on each side of every +
            Assert.Equal("Ctrl⁠+⁠Alt⁠+⁠F", HotkeyText.NoBreak("Ctrl+Alt+F"));
        }

        [Fact]
        public void A_registered_shortcut_runs_its_action_and_a_taken_one_is_refused()
        {
            Sta(() =>
            {
                using var first = MessageWindow();
                using var second = MessageWindow();
                var a = new GlobalHotkeys(first.Handle);
                var b = new GlobalHotkeys(second.Handle);
                try
                {
                    Assert.True(HotkeyText.TryParse(Rare1, out var m1, out var k1));
                    Assert.True(HotkeyText.TryParse(Rare2, out var m2, out var k2));
                    int one = 0, two = 0;
                    Assert.True(a.Register(m1, k1, () => one++), "KEY-002 a free shortcut registers");
                    Assert.True(a.Register(m2, k2, () => two++), "KEY-002 a second free shortcut registers");
                    Assert.False(b.Register(m1, k1, () => { }), "KEY-023 a shortcut already owned elsewhere can't be registered");

                    SendMessage(first.Handle, 0x0312 /*WM_HOTKEY*/, new IntPtr(0xB000), IntPtr.Zero);
                    Assert.True(one == 1 && two == 0, "KEY-002 the first shortcut has id 0xB000 and runs its action");
                    SendMessage(first.Handle, 0x0312, new IntPtr(0xB001), IntPtr.Zero);
                    Assert.True(one == 1 && two == 1, "KEY-002 the next one has id 0xB001");

                    a.Dispose();
                    SendMessage(first.Handle, 0x0312, new IntPtr(0xB000), IntPtr.Zero);
                    Assert.True(one == 1, "KEY-002 a released shortcut no longer runs");
                    Assert.True(b.Register(m1, k1, () => { }), "KEY-002 closing releases the shortcuts for others");
                }
                finally { a.Dispose(); b.Dispose(); }
            });
        }

        [Fact]
        public void Two_Pickets_shortcuts_with_the_same_keys_are_named_as_such()
        {
            var shortcuts = new[]
            {
                ("Hide or show all fences", "Ctrl+Alt+H"),
                ("Search fences", "Ctrl+Alt+F"),
                ("Bring fences in front of windows", "Ctrl+Nope"),
                ("Next desktop profile", " ctrl + alt + f "),
            };
            // KEY-024 the later shortcut with the same keys (written differently) is a repeat of the earlier one
            Assert.Equal(new string?[] { null, null, null, "Search fences" }, HotkeyText.RepeatedFrom(shortcuts));
            // KEY-024 four different shortcuts: no repeats
            Assert.Equal(new string?[] { null, null, null, null },
                         HotkeyText.RepeatedFrom(new[] { ("A", "Ctrl+Alt+H"), ("B", "Ctrl+Alt+F"), ("C", "Ctrl+Alt+Space"), ("D", "Ctrl+Alt+P") }));
            // KEY-024 the message names the box that has the keys
            Assert.Equal("Ctrl+Alt+F is already used for “Search fences”.", HotkeyText.RepeatMessage("Ctrl+Alt+F", "Search fences"));
        }

        [Fact]
        public void A_shortcut_that_cant_be_registered_is_flagged_in_Settings()
        {
            Sta(() =>
            {
                using var mine = MessageWindow();
                using var other = MessageWindow();
                var taken = new GlobalHotkeys(other.Handle);
                var hotkeys = new GlobalHotkeys(mine.Handle);
                try
                {
                    Assert.True(HotkeyText.TryParse(Rare1, out var m, out var k));
                    Assert.True(taken.Register(m, k, () => { }));

                    var w = Shell();
                    Set(w, "_hotkeys", hotkeys);
                    int ran = 0;
                    Call(w, "RegisterHotkey", "Ctrl+Nope", (Action)(() => { }));
                    Call(w, "RegisterHotkey", Rare1, (Action)(() => { }));
                    Call(w, "RegisterHotkey", Rare2, (Action)(() => ran++));
                    var problems = Get<List<string>>(w, "_hotkeyProblems");
                    // KEY-023 one sentence per problem
                    Assert.Equal(new[] { "“Ctrl+Nope” isn't a valid shortcut.", Rare1 + " is already used by another app." }, problems);

                    // The third one still registered (the first two used up ids 0xB000 and 0xB001).
                    SendMessage(mine.Handle, 0x0312, new IntPtr(0xB001), IntPtr.Zero);
                    Assert.True(ran == 1, "KEY-023 the other shortcuts still register");

                    GiveShortcutControls(w);
                    Call(w, "UpdateHotkeyStatus");
                    // KEY-023 the problems, then what to do
                    Assert.Equal("“Ctrl+Nope” isn't a valid shortcut.  " + Rare1 + " is already used by another app. Pick a different shortcut.",
                                 w.HotkeyStatus.Text);
                    Assert.True(w.HotkeyStatus.Visibility == Visibility.Visible, "KEY-023 the problems show below the boxes");

                    Get<AppConfig>(w, "_config").Options.GlobalHotkeys = false;
                    Call(w, "UpdateHotkeyStatus");
                    Assert.True(w.HotkeyStatus.Visibility == Visibility.Collapsed, "KEY-023 nothing shows with global shortcuts off");

                    Get<AppConfig>(w, "_config").Options.GlobalHotkeys = true;
                    problems.Clear();
                    Call(w, "UpdateHotkeyStatus");
                    Assert.True(w.HotkeyStatus.Visibility == Visibility.Collapsed, "KEY-023 nothing shows without problems");
                }
                finally { taken.Dispose(); hotkeys.Dispose(); }
            });
        }

        [Fact]
        public void Turned_off_none_is_registered_and_the_boxes_are_disabled()
        {
            Sta(() =>
            {
                using var mine = MessageWindow();
                var hotkeys = new GlobalHotkeys(mine.Handle);
                Assert.True(HotkeyText.TryParse(Rare3, out var m, out var k));
                Assert.True(hotkeys.Register(m, k, () => { }));

                var w = Shell();
                Set(w, "_hotkeys", hotkeys);
                GiveShortcutControls(w);
                Get<AppConfig>(w, "_config").Options.GlobalHotkeys = false;
                Call(w, "ApplyHotkeySetting");
                Call(w, "UpdateHotkeyStatus");

                Assert.True(Get<GlobalHotkeys?>(w, "_hotkeys") == null, "KEY-004 off: no shortcuts held");
                using var probe = MessageWindow();
                var check = new GlobalHotkeys(probe.Handle);
                Assert.True(check.Register(m, k, () => { }), "KEY-004 off: the shortcuts registered before are released");
                check.Dispose();
                Assert.False(w.SearchHotkeyBox.IsEnabled || w.ToggleHotkeyBox.IsEnabled || w.FrontHotkeyBox.IsEnabled || w.ProfileHotkeyBox.IsEnabled,
                             "KEY-004 off: the four boxes are disabled");

                Get<AppConfig>(w, "_config").Options.GlobalHotkeys = true;
                Call(w, "UpdateHotkeyStatus");
                Assert.True(w.SearchHotkeyBox.IsEnabled && w.ToggleHotkeyBox.IsEnabled && w.FrontHotkeyBox.IsEnabled && w.ProfileHotkeyBox.IsEnabled,
                            "KEY-004 on: the four boxes are enabled");
            });
        }

        [Fact]
        public void A_box_asks_for_a_press_and_shows_the_saved_shortcut_again()
        {
            Sta(() =>
            {
                var w = Shell();
                var o = Get<AppConfig>(w, "_config").Options;
                o.SearchHotkey = "Ctrl+Alt+1";
                o.ToggleFencesHotkey = "Ctrl+Alt+2";
                o.FrontHotkey = "Ctrl+Alt+3";
                o.ProfileHotkey = "Ctrl+Alt+4";

                foreach (var (tag, expected) in new[] { ("Search", "Ctrl+Alt+1"), ("Toggle", "Ctrl+Alt+2"), ("Front", "Ctrl+Alt+3"), ("Profile", "Ctrl+Alt+4") })
                {
                    var box = new TextBox { Tag = tag };
                    Call(w, "HotkeyBox_GotFocus", box, null);
                    // KEY-021 clicking a box asks for a press
                    Assert.Equal("Press a shortcut…", box.Text);
                    Call(w, "HotkeyBox_LostFocus", box, null);
                    // KEY-020 KEY-021 leaving it shows the saved shortcut of that box
                    Assert.Equal(expected, box.Text);
                }

                using var source = MessageWindow();
                var search = new TextBox { Tag = "Search" };
                var esc = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Escape) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                Call(w, "HotkeyBox_PreviewKeyDown", search, esc);
                Assert.True(esc.Handled, "KEY-021 Esc is taken by the box");
                // KEY-021 Esc changes nothing
                Assert.Equal("Ctrl+Alt+1", o.SearchHotkey);
            });
        }

        [Fact]
        public void Tab_and_Shift_Tab_leave_a_shortcut_box()
        {
            Sta(() =>
            {
                var w = Shell();
                using var source = MessageWindow();
                var tab = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.Tab) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                Call(w, "HotkeyBox_PreviewKeyDown", new TextBox { Tag = "Search" }, tab);
                Assert.False(tab.Handled, "KEY-026 Tab isn't taken by the box, so focus moves on");
                // KEY-026 nothing is recorded
                Assert.Equal("Ctrl+Alt+F", Get<AppConfig>(w, "_config").Options.SearchHotkey);

                Assert.True(HotkeyText.MovesFocus(ModifierKeys.None, Key.Tab), "KEY-026 Tab moves on");
                Assert.True(HotkeyText.MovesFocus(ModifierKeys.Shift, Key.Tab), "KEY-026 Shift+Tab moves back");
                Assert.False(HotkeyText.MovesFocus(ModifierKeys.Control | ModifierKeys.Alt, Key.Tab), "KEY-026 Ctrl+Alt+Tab is recorded");
                Assert.False(HotkeyText.MovesFocus(ModifierKeys.Windows | ModifierKeys.Shift, Key.Tab), "KEY-026 Win+Shift+Tab is recorded");
                Assert.False(HotkeyText.MovesFocus(ModifierKeys.None, Key.A), "KEY-026 only Tab");
            });
        }

        [Fact]
        public void Pickets_lets_go_of_its_shortcuts_while_a_box_has_focus()
        {
            const string rare = "Ctrl+Alt+Shift+F21"; // nobody else's, and not used by the other tests here
            Sta(() =>
            {
                using var mine = MessageWindow();
                using var probe = MessageWindow();
                var hotkeys = new GlobalHotkeys(mine.Handle);
                try
                {
                    var w = Shell();
                    Set(w, "_hotkeys", hotkeys);
                    int ran = 0;
                    Call(w, "RegisterHotkey", rare, (Action)(() => ran++));
                    Assert.True(HotkeyText.TryParse(rare, out var m, out var k));
                    bool OthersCanTake()
                    {
                        var other = new GlobalHotkeys(probe.Handle);
                        try { return other.Register(m, k, () => { }); }
                        finally { other.Dispose(); }
                    }
                    Assert.False(OthersCanTake(), "Pickets holds its shortcut to begin with");

                    var box = new TextBox { Tag = "Search" };
                    Call(w, "HotkeyBox_GotFocus", box, null);
                    Assert.True(OthersCanTake(), "KEY-025 while a box has focus, Pickets' shortcuts are released");

                    Call(w, "HotkeyBox_LostFocus", box, null);
                    Assert.False(OthersCanTake(), "KEY-025 leaving the box registers them again");
                    SendMessage(mine.Handle, 0x0312 /*WM_HOTKEY*/, new IntPtr(0xB000), IntPtr.Zero);
                    Assert.True(ran == 1, "KEY-025 and they run their action again");
                }
                finally { hotkeys.Dispose(); }
            });
        }

        [Fact]
        public void A_shortcut_another_app_took_meanwhile_is_let_go_for_good()
        {
            const string rare = "Ctrl+Alt+Shift+F20"; // nobody else's, and not used by the other tests here
            Assert.True(HotkeyText.TryParse(rare, out var m, out var k));
            Sta(() =>
            {
                using var mine = MessageWindow();
                using var other = MessageWindow();
                using var probe = MessageWindow();
                var hotkeys = new GlobalHotkeys(mine.Handle);
                var thief = new GlobalHotkeys(other.Handle);
                GlobalHotkeys? again = null;
                bool ProbeCanTake()
                {
                    var p = new GlobalHotkeys(probe.Handle);
                    try { return p.Register(m, k, () => { }); }
                    finally { p.Dispose(); }
                }
                try
                {
                    Assert.True(hotkeys.Register(m, k, () => { }), "Pickets holds the shortcut to begin with");
                    hotkeys.Suspend();                                  // a shortcut box got focus (KEY-025)
                    Assert.True(thief.Register(m, k, () => { }), "another app takes it meanwhile");
                    hotkeys.Resume();                                   // the box lost focus: can't take it back
                    thief.Dispose();                                    // that app lets it go
                    Assert.True(ProbeCanTake(), "the shortcut stays off");

                    hotkeys.Suspend();
                    hotkeys.Resume();                                   // the next focus change
                    Assert.True(ProbeCanTake(), "KEY-027 later focus changes don't take the keys back");
                    hotkeys.Suspend();
                    hotkeys.Resume();
                    hotkeys.Dispose();                                  // registered again from Settings (KEY-022)
                    Assert.True(ProbeCanTake(), "KEY-027 nor is it held once Pickets' shortcuts are closed");

                    again = new GlobalHotkeys(mine.Handle);
                    Assert.True(again.Register(m, k, () => { }), "KEY-027 the next registration takes it as usual");
                }
                finally { hotkeys.Dispose(); thief.Dispose(); again?.Dispose(); }
            });
        }

        [Fact]
        public void F1_help_lists_the_global_shortcuts_as_set()
        {
            Sta(() =>
            {
                var o = new AppOptions { ToggleFencesHotkey = "Ctrl+Shift+1", SearchHotkey = "Win+F7", FrontHotkey = "Alt+F9", ProfileHotkey = "Ctrl+Alt+Q" };
                var sections = Sections(new KeyboardHelpWindow(o));
                // KEY-033 the first section and its title
                Assert.Equal("Anywhere", sections[0].Title);
                // KEY-033 the four shortcuts as currently set, with what each does
                Assert.Equal(new[]
                {
                    ("Ctrl+Shift+1", "Hide or show all fences"),
                    ("Win+F7", "Search every fence"),
                    ("Alt+F9", "Bring fences in front of your windows (Esc or a click elsewhere sends them back)"),
                    ("Ctrl+Alt+Q", "Switch to the next desktop profile"),
                }, sections[0].Rows);

                o.GlobalHotkeys = false;
                // KEY-033 turned off
                Assert.Equal("Anywhere (turned off in Settings)", Sections(new KeyboardHelpWindow(o))[0].Title);
            });
        }

        [Fact]
        public void F1_help_lists_the_keys_in_fences_monitors_Quick_Look_and_with_the_mouse()
        {
            Sta(() =>
            {
                var help = new KeyboardHelpWindow(new AppOptions());
                var sections = Sections(help);
                // KEY-034 the sections, in order
                Assert.Equal(new[] { "Anywhere", "In a fence", "In a system monitor", "Quick Look", "With the mouse" }, sections.Select(s => s.Title));
                // KEY-034 the keys in a fence
                Assert.Equal(new[] { "Arrow keys, Home, End", "Shift + arrow keys", "A letter or number", "Ctrl+A", "Enter", "Space", "F2", "Delete",
                                     "Ctrl+Z", "Ctrl+Tab, Ctrl+Shift+Tab", "Ctrl + mouse wheel", "Backspace, Alt+Left", "Esc", "F6, Shift+F6", "F1" },
                             sections[1].Rows.Select(r => r.Keys));
                // KEY-034 the keys in a system monitor
                Assert.Equal(new[] { "Arrow keys, Home, End", "Enter", "Delete", "Menu key" }, sections[2].Rows.Select(r => r.Keys));
                // KEY-034 the keys in Quick Look
                Assert.Equal(new[] { "Left, Right, Up, Down", "Enter", "Esc, Space" }, sections[3].Rows.Select(r => r.Keys));
                // KEY-034 with the mouse
                Assert.Equal(new[] { "Double-click a title", "Drag a title", "Alt while dragging", "Ctrl+double-click", "Drag on the desktop",
                                     "Double-click a monitor tile", "Right-click a monitor tile" }, sections[4].Rows.Select(r => r.Keys));
                Assert.All(sections.SelectMany(s => s.Rows), r => Assert.False(string.IsNullOrWhiteSpace(r.What), "KEY-034 each key says what it does"));
                Assert.Contains(sections[1].Rows, r => r.Keys == "Ctrl+Z" && r.What == "Undo the last move, removal, tab change or deleted fence");

                var texts = LogicalTree(help).OfType<TextBlock>().Select(t => t.Text).ToList();
                Assert.Contains("Keyboard shortcuts", texts);
                Assert.True(texts.Contains("Press F1 in a fence or in the Pickets window to see this list. The shortcuts that work everywhere can be changed in Settings."),
                            "KEY-032 the intro");
                var close = LogicalTree(help).OfType<Button>().Single();
                Assert.True((string)close.Content == "Close" && close.IsCancel && close.IsDefault, "KEY-032 a Close button that Enter and Esc press");
                // KEY-031 the window's title
                Assert.Equal("Keyboard shortcuts", help.Title);
            });
        }

        // ---------- helpers ----------

        private static List<(string Title, List<(string Keys, string What)> Rows)> Sections(KeyboardHelpWindow help)
        {
            var result = new List<(string, List<(string, string)>)>();
            foreach (var child in help.Sections.Children)
            {
                if (child is TextBlock title) result.Add((title.Text, new List<(string, string)>()));
                else if (child is Grid grid)
                {
                    var rows = result[^1].Item2;
                    var cells = grid.Children.Cast<UIElement>().ToList();
                    for (int i = 0; i < cells.Count; i += 2)
                        rows.Add((((TextBlock)((Border)cells[i]).Child).Text, ((TextBlock)cells[i + 1]).Text));
                }
            }
            return result;
        }

        internal static IEnumerable<DependencyObject> LogicalTree(DependencyObject root)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            {
                yield return child;
                foreach (var d in LogicalTree(child)) yield return d;
            }
        }

        private static void GiveShortcutControls(MainWindow w)
        {
            w.HotkeyStatus = new TextBlock();
            w.SearchHotkeyBox = new TextBox();
            w.ToggleHotkeyBox = new TextBox();
            w.FrontHotkeyBox = new TextBox();
            w.ProfileHotkeyBox = new TextBox();
        }

        /// <summary>A MainWindow whose constructor never ran (so it touches no desktop, tray or
        /// settings file), with just the fields the shortcut code reads.</summary>
        private static MainWindow Shell()
        {
            var w = (MainWindow)RuntimeHelpers.GetUninitializedObject(typeof(MainWindow));
            Set(w, "_config", new AppConfig());
            Set(w, "_hotkeyProblems", new List<string>());
            return w;
        }

        private static FieldInfo Field(string name) =>
            typeof(MainWindow).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingFieldException(name);

        private static void Set(object o, string name, object? value) => Field(name).SetValue(o, value);
        private static T Get<T>(object o, string name) => (T)Field(name).GetValue(o)!;

        private static object? Call(object o, string name, params object?[] args)
        {
            var m = typeof(MainWindow).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance) ?? throw new MissingMethodException(name);
            try { return m.Invoke(o, args); }
            catch (TargetInvocationException e) { ExceptionDispatchInfo.Capture(e.InnerException!).Throw(); throw; }
        }

        private static HwndSource MessageWindow() =>
            new(new HwndSourceParameters("Pickets.Tests") { ParentWindow = new IntPtr(-3) /*HWND_MESSAGE*/, WindowStyle = 0 });

        private static void Sta(Action body)
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try { body(); }
                catch (Exception e) { error = e; }
                finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }
}
