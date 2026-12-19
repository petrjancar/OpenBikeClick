using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

public sealed partial class StatusPage : UserControl
{
    internal StatusPage(StatusViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    internal StatusViewModel ViewModel { get; }

    /// <summary>A style and not a brush: a brush looked up in code would keep the colour of the old theme.</summary>
    private Style DotStyle(CardTone tone) => (Style)Resources[tone switch
    {
        CardTone.Ok => "OkDot",
        CardTone.Busy => "BusyDot",
        CardTone.Warning => "WarningDot",
        CardTone.Error => "ErrorDot",
        CardTone.Idle => "IdleDot",
        _ => "NoneDot",
    }];

    private void OnMessageAction(object sender, RoutedEventArgs e) =>
        ViewModel.MessageActionCommand.Execute((sender as FrameworkElement)?.Tag as MessageBarModel);
}
