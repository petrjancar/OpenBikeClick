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

    private void OnMessageAction(object sender, RoutedEventArgs e) =>
        ViewModel.MessageActionCommand.Execute((sender as FrameworkElement)?.Tag as MessageBarModel);
}
