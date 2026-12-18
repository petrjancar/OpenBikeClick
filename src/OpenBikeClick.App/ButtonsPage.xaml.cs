using Microsoft.UI.Xaml.Controls;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

/// <summary>The Buttons page: the controller drawing with what each button does (buttons-page design D2 to D6).</summary>
public sealed partial class ButtonsPage : UserControl
{
    internal ButtonsPage(ButtonsViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    internal ButtonsViewModel ViewModel { get; }
}
