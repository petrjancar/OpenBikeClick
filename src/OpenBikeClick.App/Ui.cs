using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

/// <summary>Small conversions used by the pages' x:Bind expressions.</summary>
internal static class Ui
{
    public static Visibility Visible(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public static Visibility Collapsed(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

    public static Visibility Visible(string? value) => string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;

    public static string Time(DateTimeOffset at) => at.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    public static InfoBarSeverity Severity(MessageSeverity severity) => severity switch
    {
        MessageSeverity.Error => InfoBarSeverity.Error,
        MessageSeverity.Warning => InfoBarSeverity.Warning,
        _ => InfoBarSeverity.Informational,
    };

    public static Brush ToneBrush(CardTone tone) => (Brush)Application.Current.Resources[tone switch
    {
        CardTone.Ok => "SystemFillColorSuccessBrush",
        CardTone.Busy => "AccentFillColorDefaultBrush",
        CardTone.Warning => "SystemFillColorCautionBrush",
        CardTone.Error => "SystemFillColorCriticalBrush",
        CardTone.Idle => "SystemFillColorNeutralBrush",
        _ => "ControlStrongStrokeColorDisabledBrush",
    }];
}
