using System.Windows;

namespace Pickets
{
    /// <summary>First-run welcome (also Help → Welcome tour). Offers to Auto-Import the desktop.</summary>
    public partial class WelcomeDialog : Window
    {
        public bool OrganizeRequested { get; private set; }

        public WelcomeDialog(AppOptions? options = null)
        {
            InitializeComponent();
            Pickets.Services.DarkTitleBar.Apply(this);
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
            SearchKeys.Text = "Search fences";
            SearchWhat.Text = "on the Home page searches every fence. ";
            ToggleKeys.Text = "Hide all fences";
            ToggleWhat.Text = "on the Home page hides or shows them.";
        }

        private void Organize_Click(object sender, RoutedEventArgs e)
        {
            OrganizeRequested = true;
            DialogResult = true;
        }

        private void Skip_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
