using System.Windows;
using Pickets.Services;

namespace Pickets
{
    /// <summary>First-run welcome (also Help → Welcome tour). Offers to Auto-Import the desktop.</summary>
    public partial class WelcomeDialog : Window
    {
        public bool OrganizeRequested { get; private set; }

        public WelcomeDialog(AppOptions? options = null, string? desktopLabel = null)
        {
            InitializeComponent();
            Pickets.Services.DarkTitleBar.Apply(this);
            DesktopExplanation.Text = Loc.Format("Welcome_YourDesktopStaysAsItIs", desktopLabel ?? Loc.Get("Desktop_Label"));
            ShowShortcuts(options ?? new AppOptions());
        }

        // The tip names the user's own shortcuts, or Home's buttons when global shortcuts are off (APP-081).
        private void ShowShortcuts(AppOptions o)
        {
            if (o.GlobalHotkeys)
            {
                SearchKeys.Text = o.SearchHotkey;
                ToggleKeys.Text = o.ToggleFencesHotkey;
                return;
            }
            SearchKeys.Text = Loc.Get("Search_Title");
            SearchWhat.Text = Loc.Get("Welcome_OnTheHomePageSearchesEvery");
            ToggleKeys.Text = Loc.Get("Welcome_HideAllFences");
            ToggleWhat.Text = Loc.Get("Welcome_OnTheHomePageHidesOr");
        }

        private void Organize_Click(object sender, RoutedEventArgs e)
        {
            OrganizeRequested = true;
            DialogResult = true;
        }

        private void Skip_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
