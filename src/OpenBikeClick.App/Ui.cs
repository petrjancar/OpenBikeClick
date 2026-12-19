using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

/// <summary>Small conversions used by the pages' x:Bind expressions.</summary>
internal static class Ui
{
    public static Visibility Visible(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public static string Time(DateTimeOffset at) => at.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    public static InfoBarSeverity Severity(MessageSeverity severity) => severity switch
    {
        MessageSeverity.Error => InfoBarSeverity.Error,
        MessageSeverity.Warning => InfoBarSeverity.Warning,
        _ => InfoBarSeverity.Informational,
    };
}
