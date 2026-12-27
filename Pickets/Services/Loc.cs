using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Resources;

namespace Pickets.Services
{
    internal static class Loc
    {
        public const string SystemDefault = "system";
        public const string English = "en-US";

        private static readonly ResourceManager Strings = new("Pickets.Resources.Strings", typeof(Loc).Assembly);
        private static CultureInfo _culture = CultureInfo.InvariantCulture;

        // Single-file builds have no satellite directories to scan.
        public static readonly string[] Languages = [SystemDefault, English, .. typeof(Loc).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().Where(a => a.Key == "PicketsLanguage")
            .Select(a => a.Value!).Order(StringComparer.Ordinal)];

        // Match WPF font fallback to the catalog, e.g. zh-CN → zh-Hans.
        public static CultureInfo Initialize(string language)
        {
            var requested = language == SystemDefault ? CultureInfo.CurrentUICulture : CultureInfo.GetCultureInfo(language);
            _culture = CatalogFor(requested);
            return _culture;
        }

        internal static CultureInfo CatalogFor(CultureInfo culture)
        {
            // .NET goes from es-MX straight to es, the Spanish of Spain.
            if (culture.TwoLetterISOLanguageName == "es" && !culture.IsNeutralCulture
                && culture.Name is not ("es-ES" or "es-GQ") && Languages.Contains("es-419"))
                return CultureInfo.GetCultureInfo("es-419");
            for (; culture.Name.Length > 0; culture = culture.Parent)
                if (Languages.Contains(culture.Name)) return culture;
            return CultureInfo.GetCultureInfo(English);
        }

        public static string LanguageTag => _culture.IetfLanguageTag;

        public static string Get(string key, CultureInfo? culture = null) => Strings.GetString(key, culture ?? _culture)
            ?? throw new MissingManifestResourceException("Missing English string: " + key);

        public static string Format(string key, params object?[] args) => string.Format(Get(key), args);

        public static string LanguageName(string language) => language == SystemDefault
            ? Get("Language_System")
            : Get("Language_Name", CultureInfo.GetCultureInfo(language));
    }
}
