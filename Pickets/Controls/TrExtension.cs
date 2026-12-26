using System;
using System.Windows.Markup;
using Pickets.Services;

namespace Pickets.Controls
{
    public sealed class TrExtension(string key) : MarkupExtension
    {
        public static XmlLanguage Language => XmlLanguage.GetLanguage(Loc.LanguageTag);

        public override object ProvideValue(IServiceProvider serviceProvider) => Loc.Get(key);
    }
}
