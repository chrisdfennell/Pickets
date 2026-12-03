using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using Pickets.Services;
using Xunit;
using static Pickets.UiTests.Specs.AppSpecUi;
using WinForms = System.Windows.Forms;

namespace Pickets.UiTests.Specs
{
    /// <summary>Which actions record an undo step and what undoing does to the fence windows
    /// (docs/specs/undo.md), with real fence windows and a MainWindow shell (AppSpecUi.Shell).</summary>
    public class UndoSpecUiTests
    {
        private static string[] Files(params string[] names)
        {
            var dir = Ui.TempFolder();
            return names.Select(n => { var p = Path.Combine(dir, n); File.WriteAllText(p, "x"); return p; }).ToArray();
        }

        private static FenceModel Fence(string name, double left, params string[] items) =>
            new() { Name = name, Left = left, Top = 100, Width = 320, Height = 220, ItemPaths = items.ToList() };

        /// <summary>Runs <paramref name="body"/> with fences recording their undo steps in <c>steps</c>.</summary>
        private static void Recording(Action<List<string>> body)
        {
            var steps = new List<string>();
            FenceWindow.RequestUndoable = (d, a) => { steps.Add(d); a(); };
            try { body(steps); }
            finally { FenceWindow.RequestUndoable = null; }
        }

        [Fact]
        public void Moving_items_into_a_fence_or_onto_a_tab_is_a_step()
        {
            Ui.Run(() => Recording(steps =>
            {
                FenceWindow.Options = new AppOptions();
                var f = Files("a.txt", "b.txt", "c.txt");
                var model = Fence("Work", 100);
                model.Tabs = new() { new FenceTab { Name = "Main" }, new FenceTab { Name = "Docs" } };
                var work = new FenceWindow(model);
                work.Show();
                Ui.Pump(500);

                work.TakeItems(new[] { f[0], f[1] });
                work.TakeItems(new[] { f[2] }, tab: 1);

                // UNDO-001 named after the fence, or the tab they went onto
                Assert.Equal(new[] { "Move 2 items to “Work”", "Move 1 item to “Docs”" }, steps);
                Assert.True(model.ItemPaths.Count == 3 && model.Tabs[1].ItemPaths.SequenceEqual(new[] { f[2] }), "UNDO-001 and the move happened");
            }));
        }

        [Fact]
        public void Rearranging_tiles_is_a_step()
        {
            Ui.Run(() => Recording(steps =>
            {
                FenceWindow.Options = new AppOptions();
                var f = Files("a.txt", "b.txt", "c.txt");
                var model = Fence("Work", 100, f);
                var work = new FenceWindow(model);
                work.Show();
                Ui.Pump(500);

                typeof(FenceWindow).GetMethod("ReorderItems", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(work, new object?[] { new[] { f[2] }, work.ItemsSource[0] });

                // UNDO-002 the step's name
                Assert.Equal(new[] { "Rearrange items" }, steps);
                // UNDO-002 and the new order
                Assert.Equal(new[] { f[2], f[0], f[1] }, model.ItemPaths);
            }));
        }

        [Fact]
        public void Adding_and_renaming_tabs_are_steps_unless_canceled()
        {
            Ui.Run(() => Recording(steps =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Work", 100, Files("a.txt"));
                var work = new FenceWindow(model);
                work.Show();
                Ui.Pump(500);
                void Run(string method, params object?[] args) =>
                    typeof(FenceWindow).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(work, args);

                AnswerInput(null);
                Run("AddTab_Click", work, new System.Windows.RoutedEventArgs());
                Assert.True(steps.Count == 0, "UNDO-003 canceling Add tab records nothing");

                AnswerInput("Docs");
                Run("AddTab_Click", work, new System.Windows.RoutedEventArgs());
                AnswerInput("Papers");
                Run("RenameTab", 1);
                AnswerInput(null);
                Run("RenameTab", 1);

                // UNDO-003 one step each for add and rename; the canceled ones none
                Assert.Equal(new[] { "Add tab", "Rename tab" }, steps);
                // UNDO-003 and the tabs changed
                Assert.Equal(new[] { "Main", "Papers" }, model.Tabs.Select(t => t.Name));
            }));
        }

        [Fact]
        public void Deleting_a_fence_is_a_step_once_confirmed()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var f = Files("a.txt");
                var work = Fence("Work", 100, f);
                var empty = Fence("Spare", 450);
                var fences = new List<FenceModel> { work, empty };
                var shell = Shell(fences, Path.Combine(Ui.TempFolder(), "config.json"));
                var history = History(shell);
                var workWin = Open(shell, work);
                var emptyWin = Open(shell, empty);
                Ui.Pump(500);

                AnswerMessage("Cancel");
                workWin.RequestDelete();
                Assert.True(history.Count == 0 && fences.Contains(work), "UNDO-004 Cancel records nothing");

                AnswerMessage("OK");
                workWin.RequestDelete();
                // UNDO-004 deleting a fence
                Assert.Equal("Delete fence “Work”", history.NextDescription);
                Assert.True(!fences.Contains(work) && fences.Any(m => m.Name == "Desktop" && m.ItemPaths.SequenceEqual(f)),
                            "UNDO-004 the fence is gone, its item back in the Desktop fence");

                AnswerMessage("OK");
                emptyWin.RequestDelete();
                // UNDO-004 an empty one too
                Assert.Equal("Delete fence “Spare”", history.NextDescription);
                // UNDO-004 one step each
                Assert.Equal(2, history.Count);
            });
        }

        [Fact]
        public void Remove_from_fence_and_move_to_new_fence_are_steps()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var f = Files("a.txt", "b.txt", "c.txt");
                var work = Fence("Work", 100, f);
                var fences = new List<FenceModel> { work };
                var shell = Shell(fences, Path.Combine(Ui.TempFolder(), "config.json"));
                var history = History(shell);
                var win = Open(shell, work);
                Ui.Pump(500);

                win.ItemsSource[0].IsSelected = true;
                Call(shell, "RemoveSelectedFromFences");
                // UNDO-005 Remove from fence
                Assert.Equal("Remove from fence", history.NextDescription);
                Assert.True(!work.ItemPaths.Contains(f[0]) && fences.Any(m => m.Name == "Desktop" && m.ItemPaths.Contains(f[0])),
                            "UNDO-005 the item went back to the Desktop fence");

                AnswerInput(null); // the new fence asks for a name
                Call(shell, "CreateFenceWithItems", win, new List<string> { f[1], f[2] });
                // UNDO-005 Move to new fence
                Assert.Equal("Move 2 items to a new fence", history.NextDescription);
                AnswerInput(null);
                Call(shell, "CreateFenceWithItems", win, new List<string> { f[1] });
                // UNDO-005 one item
                Assert.Equal("Move 1 item to a new fence", history.NextDescription);
            });
        }

        [Fact]
        public void Deleting_items_to_the_Recycle_Bin_is_not_a_step()
        {
            Ui.Run(() => Recording(steps =>
            {
                FenceWindow.Options = new AppOptions();
                // This PC: released, never sent to the real Recycle Bin.
                var model = Fence("Work", 100, "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");
                var work = new FenceWindow(model);
                work.Show();
                Ui.Pump(500);
                Assert.True(work.ItemsSource.Count == 1);
                work.ItemsSource[0].IsSelected = true;

                var failed = work.DeleteSelectedItemsNoConfirm();

                Assert.True(failed.Count == 0 && model.ItemPaths.Count == 0, "UNDO-008 the item was deleted");
                Assert.True(steps.Count == 0, "UNDO-008 deleting records no undo step");
            }));
        }

        [Fact]
        public void Undo_reopens_a_deleted_fence_keeps_a_closed_one_closed_and_saves()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var desktop = Fence("Desktop", 100);
                var work = Fence("Work", 450);
                var old = Fence("Old", 800);
                old.Closed = true;
                var fences = new List<FenceModel> { desktop, work, old };
                // Nothing here may hold desktop items: undo would then take over the real desktop.
                Assert.False(DesktopTakeover.HoldsDesktopItems(fences));
                var config = Path.Combine(Ui.TempFolder(), "config.json");
                var shell = Shell(fences, config);
                Open(shell, desktop);
                var workWin = Open(shell, work);
                var oldWin = Open(shell, old);
                Ui.Pump(500);

                Call(shell, "Undoable", "Delete all fences", (Action)(() =>
                {
                    fences.Remove(work); fences.Remove(old);
                    workWin.Close(); oldWin.Close();
                }));
                Ui.Pump(300);
                Assert.DoesNotContain(OpenWindows(shell), w => w.Model == work);

                Call(shell, "Undo");
                Ui.Pump(500);

                // UNDO-024 the fences are back in the list
                Assert.Equal(new[] { desktop, work, old }, fences);
                var back = OpenWindows(shell).Single(w => w.Model == work);
                Assert.True(back.IsVisible, "UNDO-024 a fence brought back opens on the desktop");
                var closed = OpenWindows(shell).Single(w => w.Model == old);
                Assert.True(!closed.IsVisible && closed.IsClosedByUser, "UNDO-024 one that was closed stays closed");
                Assert.True(File.Exists(config) && File.ReadAllText(config).Contains("\"Work\"") && File.ReadAllText(config).Contains("\"Old\""),
                            "UNDO-024 the result is saved");
            });
        }

        [Fact]
        public void Replacing_the_fences_clears_the_history()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fences = new List<FenceModel> { Fence("Desktop", 100) };
                var shell = Shell(fences, Path.Combine(Ui.TempFolder(), "config.json"));
                Open(shell, fences[0]);
                Call(shell, "Undoable", "Add tab", (Action)(() => { }));
                Assert.Equal(1, History(shell).Count);

                var replacement = new List<FenceModel> { Fence("Home", 300) };
                Assert.False(DesktopTakeover.HoldsDesktopItems(replacement));
                Call(shell, "ReplaceFences", replacement);
                Ui.Pump(300);

                Assert.True(History(shell).Count == 0, "UNDO-012 restoring a layout or switching profiles forgets the steps");
            });
        }

        [Fact]
        public void The_tray_Undo_entry_says_what_it_will_undo()
        {
            Ui.Run(() =>
            {
                var shell = Shell(new List<FenceModel> { Fence("Desktop", 100) }, Path.Combine(Ui.TempFolder(), "config.json"));
                Call(shell, "InitTrayIcon");
                var tray = Get<WinForms.NotifyIcon>(shell, "_tray");
                var menu = Get<WinForms.ContextMenuStrip>(shell, "_trayMenu");
                try
                {
                    var undo = menu.Items[1];
                    void Opening() => typeof(WinForms.ToolStripDropDown).GetMethod("OnOpening", BindingFlags.NonPublic | BindingFlags.Instance)!
                                          .Invoke(menu, new object[] { new CancelEventArgs() });

                    Opening();
                    Assert.True(undo.Text == "Undo" && !undo.Enabled, "UNDO-032 nothing to undo: plain Undo, disabled");
                    Call(shell, "Undoable", "Delete fence “Work”", (Action)(() => { }));
                    Assert.True(undo.Text == "Undo", "UNDO-032 brought up to date when the menu opens");
                    Opening();
                    Assert.True(undo.Text == "Undo: Delete fence “Work”" && undo.Enabled, "UNDO-032 says the step it will undo");
                }
                finally
                {
                    tray.Visible = false;
                    tray.Dispose();
                    menu.Dispose();
                }
            });
        }
    }
}
