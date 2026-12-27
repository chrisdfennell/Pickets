using System.Resources;

namespace Pickets.UiTests
{
    // With no profile the app follows Windows. Tests with an existing English profile
    // still check the exact English wording independently of this machine's language.
    internal static class FirstRun
    {
        private static readonly ResourceManager Strings = new("Pickets.Resources.Strings", typeof(AppConfig).Assembly);
        public static string Text(string key) => Strings.GetString(key) ?? throw new MissingManifestResourceException(key);
        public static string Format(string key, params object[] args) => string.Format(Text(key), args);
        public static string Fence(string name) => Format("Fence_WindowTitle", name);
        public static string ImportDone => Text("Import_Summary").Split('\n')[0];
    }
}
