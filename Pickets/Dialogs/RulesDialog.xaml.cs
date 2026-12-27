using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

using MessageBox = Pickets.ThemedMessageBox;
using Pickets.Services;

namespace Pickets
{
    /// <summary>Edits the auto-organize rules (Settings → Edit auto-organize rules…).</summary>
    public partial class RulesDialog : Window
    {
        public sealed class RuleRow : INotifyPropertyChanged
        {
            private RuleKind _kind;
            private string _valueText = "";
            private string _target = "";
            private int _number;

            public RuleKind Kind
            {
                get => _kind;
                set
                {
                    _kind = value;
                    OnChanged();
                    OnChanged(nameof(KindLabel));
                    OnChanged(nameof(ValueVisibility));
                    OnChanged(nameof(ValueHint));
                }
            }

            public string KindLabel => LabelFor(Kind);
            public bool HasValue => Kind is RuleKind.Extensions or RuleKind.NamePattern or RuleKind.OlderThan or RuleKind.LargerThan;
            public Visibility ValueVisibility => HasValue ? Visibility.Visible : Visibility.Hidden;
            public string ValueHint => Kind switch
            {
                RuleKind.Extensions => Loc.Get("Rules_FileTypesEGPngJpg"),
                RuleKind.NamePattern => Loc.Get("Rules_NamesEGInvoiceScreenshotAnything"),
                RuleKind.OlderThan => Loc.Format("Rules_DaysEG30TipUse", TargetLabel(MainWindow.CatchAllFenceName)),
                RuleKind.LargerThan => Loc.Get("Rules_SizeInMBEG100"),
                _ => ""
            };
            // File types, name patterns, or a number of days / MB, depending on Kind.
            public string ValueText { get => _valueText; set { _valueText = value; OnChanged(); } }

            // A menu choice has a saved name. Never translate typed text back into one (ORG-029).
            internal Func<string, string> TargetLabel { get; init; } = name => name;
            public string Target
            {
                get => _target;
                set { _target = value; OnChanged(); OnChanged(nameof(TargetText)); }
            }
            public string TargetText
            {
                get => TargetLabel(_target);
                set { _target = value; OnChanged(nameof(Target)); }
            }

            public int Number { get => _number; set { _number = value; OnChanged(); } }

            public event PropertyChangedEventHandler? PropertyChanged;
            private void OnChanged([CallerMemberName] string? name = null) =>
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        internal static string LabelFor(RuleKind kind) => kind switch
        {
            RuleKind.Executable => Loc.Get("Rules_AppsAndAppShortcuts"),
            RuleKind.Folder => Loc.Get("Rules_Folders"),
            RuleKind.Extensions => Loc.Get("Rules_FilesOfType"),
            RuleKind.NamePattern => Loc.Get("Rules_NamesLike"),
            RuleKind.OlderThan => Loc.Get("Rules_NotChangedInDays"),
            RuleKind.LargerThan => Loc.Get("Rules_LargerThanMB"),
            _ => Loc.Get("Rules_AnythingElse")
        };

        private static readonly RuleKind[] KindOrder =
        {
            RuleKind.Executable, RuleKind.Folder, RuleKind.Extensions, RuleKind.NamePattern,
            RuleKind.OlderThan, RuleKind.LargerThan, RuleKind.Any
        };

        private readonly ObservableCollection<RuleRow> _rows = new();
        private readonly IReadOnlyList<string> _fenceNames;
        private readonly Func<string, string> _targetLabel;

        public List<FenceRule> Rules { get; private set; } = new();
        public bool AutoOrganize => ChkAutoOrganize.IsChecked == true;
        public bool ApplyNow { get; private set; }

        public RulesDialog(IEnumerable<FenceRule> rules, bool autoOrganize, IEnumerable<string> fenceNames,
                           string? desktopLabel = null, Func<string, string?>? labelFor = null)
        {
            InitializeComponent();
            Pickets.Services.DarkTitleBar.Apply(this);
            var names = fenceNames.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            desktopLabel ??= DesktopTakeover.DesktopLabel(names, Loc.Get("Desktop_Label"));
            _targetLabel = name => string.Equals(name, MainWindow.CatchAllFenceName, StringComparison.OrdinalIgnoreCase)
                ? desktopLabel : labelFor?.Invoke(name) ?? name;
            _fenceNames = names.OrderBy(_targetLabel).ToList();
            Instructions.Text = Loc.Format("Rules_WhenSomethingNewAppearsOnYour", desktopLabel);
            SortButton.Content = Loc.Format("Rules_SaveSortDesktopFenceNow", desktopLabel);
            SortButton.ToolTip = Loc.Format("Rules_SaveThenMoveItemsAlreadyIn", desktopLabel);
            ChkAutoOrganize.IsChecked = autoOrganize;
            Load(rules);
            RuleList.ItemsSource = _rows;
            _rows.CollectionChanged += (_, __) => Renumber();
        }

        private void Load(IEnumerable<FenceRule> rules)
        {
            _rows.Clear();
            foreach (var r in rules)
                _rows.Add(new RuleRow
                {
                    TargetLabel = _targetLabel,
                    Kind = r.Kind,
                    ValueText = r.Kind switch
                    {
                        RuleKind.Extensions => string.Join(" ", r.Extensions),
                        RuleKind.NamePattern => r.Pattern,
                        RuleKind.OlderThan or RuleKind.LargerThan =>
                            r.Amount.ToString(System.Globalization.CultureInfo.CurrentCulture),
                        _ => ""
                    },
                    Target = r.TargetFence
                });
            Renumber();
        }

        private void Renumber()
        {
            for (int i = 0; i < _rows.Count; i++) _rows[i].Number = i + 1;
        }

        private static RuleRow? RowOf(object sender) => (sender as FrameworkElement)?.DataContext as RuleRow;

        private void Kind_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement fe || RowOf(sender) is not RuleRow row) return;
            var menu = new ContextMenu { PlacementTarget = fe, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            foreach (RuleKind k in KindOrder)
            {
                var mi = new MenuItem { Header = LabelFor(k), IsCheckable = true, IsChecked = row.Kind == k };
                mi.Click += (_, __) => row.Kind = k;
                menu.Items.Add(mi);
            }
            menu.IsOpen = true;
        }

        private void PickFence_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement fe || RowOf(sender) is not RuleRow row) return;
            var menu = new ContextMenu { PlacementTarget = fe, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            if (_fenceNames.Count == 0)
                menu.Items.Add(new MenuItem { Header = Loc.Get("Rules_NoFencesYetTypeAName"), IsEnabled = false });
            foreach (var name in _fenceNames)
            {
                var mi = new MenuItem { Header = _targetLabel(name) };
                mi.Click += (_, __) => row.Target = name;
                menu.Items.Add(mi);
            }
            menu.IsOpen = true;
        }

        private void Up_Click(object sender, RoutedEventArgs e)
        {
            if (RowOf(sender) is not RuleRow row) return;
            int i = _rows.IndexOf(row);
            if (i > 0) _rows.Move(i, i - 1);
        }

        private void Down_Click(object sender, RoutedEventArgs e)
        {
            if (RowOf(sender) is not RuleRow row) return;
            int i = _rows.IndexOf(row);
            if (i >= 0 && i < _rows.Count - 1) _rows.Move(i, i + 1);
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (RowOf(sender) is RuleRow row) _rows.Remove(row);
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            // New rules go above a trailing "Anything else" catch-all, or they could never match.
            var row = new RuleRow { TargetLabel = _targetLabel, Kind = RuleKind.Extensions };
            int at = _rows.Count;
            while (at > 0 && _rows[at - 1].Kind == RuleKind.Any) at--;
            _rows.Insert(at, row);
        }

        private void Reset_Click(object sender, RoutedEventArgs e) => Load(new AppConfig().Rules);

        private void Save_Click(object sender, RoutedEventArgs e) => TrySave(applyNow: false);

        private void SaveAndApply_Click(object sender, RoutedEventArgs e) => TrySave(applyNow: true);

        private void TrySave(bool applyNow)
        {
            var rules = new List<FenceRule>();
            foreach (var row in _rows)
            {
                var target = row.Target.Trim();
                if (target.Length == 0)
                {
                    MessageBox.Show(Loc.Format("Rules_RuleNeedsAFenceToPut", row.Number), Loc.Get("Rules_AutoOrganizeRules"),
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var rule = new FenceRule { Kind = row.Kind, TargetFence = target };
                string? problem = null;
                switch (row.Kind)
                {
                    case RuleKind.Extensions:
                        rule.Extensions = ParseExtensions(row.ValueText);
                        if (rule.Extensions.Count == 0) problem = Loc.Get("Rules_NeedsAtLeastOneFileType");
                        break;
                    case RuleKind.NamePattern:
                        rule.Pattern = row.ValueText.Trim();
                        if (Pickets.Services.PortalFilter.ParsePatterns(rule.Pattern).Count == 0)
                            problem = Loc.Get("Rules_NeedsAtLeastOneNameLike");
                        break;
                    case RuleKind.OlderThan:
                    case RuleKind.LargerThan:
                        problem = AmountProblem(row.Kind, row.ValueText, System.Globalization.CultureInfo.CurrentCulture, out var amount);
                        if (problem == null) rule.Amount = amount;
                        break;
                }
                if (problem != null)
                {
                    MessageBox.Show(Loc.Format("Rules_Rule", row.Number, problem), Loc.Get("Rules_AutoOrganizeRules"),
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                rules.Add(rule);
            }

            Rules = rules;
            ApplyNow = applyNow;
            DialogResult = true;
        }

        /// <summary>The number of a "Not changed in" or "Larger than" rule as the region writes it: the
        /// problem to show after "Rule N ", or null when it's a usable number (ORG-033, ORG-037).
        /// .NET reads 1e400 and ∞ as infinity, which config.json can't hold.</summary>
        internal static string? AmountProblem(RuleKind kind, string text, System.Globalization.CultureInfo culture, out double amount)
        {
            bool days = kind == RuleKind.OlderThan;
            if (!double.TryParse(text.Trim(), System.Globalization.NumberStyles.Float, culture, out amount) || !(amount > 0))
                return days ? Loc.Get("Rules_NeedsANumberOfDaysLike") : Loc.Get("Rules_NeedsASizeInMBLike");
            if (amount > MaxAmount) // infinity too
                return days ? Loc.Format("Rules_NeedsANumberOfDaysUp", MaxAmount) : Loc.Format("Rules_NeedsASizeInMBUp", MaxAmount);
            return null;
        }

        // The same limit an imported layout gets (LAYOUT-028), so a rule survives an export and import.
        internal const int MaxAmount = 36500;

        /// <summary>"png, .JPG;gif" → [".png", ".jpg", ".gif"]</summary>
        internal static List<string> ParseExtensions(string text) =>
            text.Split(new[] { ' ', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim().TrimStart('*').ToLowerInvariant())
                .Select(t => t.StartsWith('.') ? t : "." + t)
                .Where(t => t.Length > 1)
                .Distinct()
                .ToList();
    }
}
