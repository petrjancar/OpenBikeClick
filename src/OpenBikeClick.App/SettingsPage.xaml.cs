using Microsoft.UI.Xaml.Controls;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

public sealed partial class SettingsPage : UserControl
{
    internal SettingsPage(SettingsViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    internal SettingsViewModel ViewModel { get; }

    internal string VersionLine => $"Version {ViewModel.Version} · MIT licence";
}
