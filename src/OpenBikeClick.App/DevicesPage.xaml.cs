using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

public sealed partial class DevicesPage : UserControl
{
    internal DevicesPage(DevicesViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    internal DevicesViewModel ViewModel { get; }

    internal string EmptyTitle => DevicesViewModel.EmptyTitle;

    internal string EmptyMessage => DevicesViewModel.EmptyMessage;

    internal string PairingHint => DevicesViewModel.PairingHint;

    private static DeviceItem? ItemOf(object sender) => (sender as FrameworkElement)?.Tag as DeviceItem;

    private void OnConnect(object sender, RoutedEventArgs e) => ViewModel.ConnectCommand.Execute(ItemOf(sender));

    private void OnForget(object sender, RoutedEventArgs e) => ViewModel.ForgetCommand.Execute(ItemOf(sender));
}
