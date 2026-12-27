using System.Windows;
using System.Windows.Controls;
using Pickets.Services;

namespace Pickets
{
    /// <summary>F1: every keyboard shortcut (and the mouse tricks that go with them), including
    /// the global ones as currently set in Settings.</summary>
    public partial class KeyboardHelpWindow : Window
    {
        public KeyboardHelpWindow(AppOptions options)
        {
            InitializeComponent();
            Pickets.Services.DarkTitleBar.Apply(this);

            string off = options.GlobalHotkeys ? "" : Loc.Get("Keyboard_TurnedOffInSettings");
            AddSection(Loc.Get("Keyboard_Anywhere") + off,
                (options.ToggleFencesHotkey, Loc.Get("Keyboard_HideOrShowAllFences")),
                (options.SearchHotkey, Loc.Get("Keyboard_SearchEveryFence")),
                (options.FrontHotkey, Loc.Get("Keyboard_BringFencesInFrontOfYour")),
                (options.ProfileHotkey, Loc.Get("Keyboard_SwitchToTheNextDesktopProfile")));

            AddSection(Loc.Get("Keyboard_InAFence"),
                (Loc.Get("Keyboard_ArrowKeysHomeEnd"), Loc.Get("Keyboard_MoveBetweenItems")),
                (Loc.Get("Keyboard_ShiftArrowKeys"), Loc.Get("Keyboard_SelectMoreItems")),
                (Loc.Get("Keyboard_ALetterOrNumber"), Loc.Get("Keyboard_JumpToTheNextItemStarting")),
                ("Ctrl+A", Loc.Get("Keyboard_SelectEverythingInTheFence")),
                ("Enter", Loc.Get("Keyboard_OpenTheSelectedItems")),
                ("Space", Loc.Get("Keyboard_QuickLookALargePreview")),
                ("F2", Loc.Get("Keyboard_RenameTheSelectedItemOrThe")),
                ("Delete", Loc.Get("Keyboard_MoveTheSelectedItemsToThe")),
                ("Ctrl+Z", Loc.Get("Keyboard_UndoTheLastMoveRemovalTab")),
                ("Ctrl+Tab, Ctrl+Shift+Tab", Loc.Get("Keyboard_NextOrPreviousTab")),
                (Loc.Get("Keyboard_CtrlMouseWheel"), Loc.Get("Keyboard_BiggerOrSmallerIcons")),
                (Loc.Get("Keyboard_BackspaceAltLeft"), Loc.Get("Keyboard_UpOneFolderInAFolder")),
                ("Esc", Loc.Get("Keyboard_ClearTheSelection")),
                (Loc.Get("Keyboard_F6ShiftF6"), Loc.Get("Keyboard_NextOrPreviousFence")),
                ("F1", Loc.Get("Keyboard_ThisList")));

            AddSection(Loc.Get("Keyboard_InASystemMonitor"),
                (Loc.Get("Keyboard_ArrowKeysHomeEnd"), Loc.Get("Keyboard_MoveBetweenTiles")),
                ("Enter", Loc.Get("Keyboard_OpenDetailsTaskManagerTheDrive")),
                ("Delete", Loc.Get("Keyboard_RemoveTheTile")),
                (Loc.Get("Keyboard_MenuKey"), Loc.Get("Keyboard_TheTilesMenuRenameGraphOn")));

            AddSection(Loc.Get("Preview_Title"),
                (Loc.Get("Keyboard_LeftRightUpDown"), Loc.Get("Keyboard_PreviousOrNextItemInThe")),
                ("Enter", Loc.Get("Keyboard_OpenTheItem")),
                (Loc.Get("Keyboard_EscSpace"), Loc.Get("Keyboard_CloseThePreview")));

            AddSection(Loc.Get("Keyboard_WithTheMouse"),
                (Loc.Get("Keyboard_DoubleClickATitle"), Loc.Get("Keyboard_RollTheFenceUpOrOpen")),
                (Loc.Get("Keyboard_DragATitle"), Loc.Get("Keyboard_MoveTheFenceAndTheFences")),
                (Loc.Get("Keyboard_AltWhileDragging"), Loc.Get("Keyboard_MoveFreelyNoSnappingAndOut")),
                (Loc.Get("Keyboard_CtrlDoubleClick"), Loc.Get("Keyboard_OpenAFolderInAPortal")),
                (Loc.Get("Keyboard_DragOnTheDesktop"), Loc.Get("Keyboard_SelectItemsAcrossFencesRightDrag")),
                (Loc.Get("Keyboard_DoubleClickAMonitorTile"), Loc.Get("Keyboard_OpenDetailsForThatReading")),
                (Loc.Get("Keyboard_RightClickAMonitorTile"), Loc.Get("Keyboard_RenameGraphOnOrOffMove")));
        }

        private void AddSection(string title, params (string Keys, string What)[] rows)
        {
            Sections.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, Sections.Children.Count == 0 ? 4 : 18, 0, 6)
            });

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            foreach (var (keys, what) in rows)
            {
                int row = grid.RowDefinitions.Count;
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                var keyCap = new Border
                {
                    Child = new TextBlock { Text = keys, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap },
                    Padding = new Thickness(8, 3, 8, 3),
                    Margin = new Thickness(0, 3, 12, 3),
                    CornerRadius = new CornerRadius(5),
                    BorderThickness = new Thickness(1),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                    VerticalAlignment = System.Windows.VerticalAlignment.Top
                };
                keyCap.SetResourceReference(Border.BackgroundProperty, "Dlg.Card");
                keyCap.SetResourceReference(Border.BorderBrushProperty, "Dlg.CardEdge");
                Grid.SetRow(keyCap, row);
                grid.Children.Add(keyCap);

                var text = new TextBlock { Text = what, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 3) };
                text.SetResourceReference(TextBlock.ForegroundProperty, "Dlg.Body");
                Grid.SetRow(text, row);
                Grid.SetColumn(text, 1);
                grid.Children.Add(text);
            }
            Sections.Children.Add(grid);
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
