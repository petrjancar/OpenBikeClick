using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace OpenBikeClick.App;

/// <summary>
/// The controller drawing on the Buttons page. UI Automation sees it as one image with the name set in XAML, and
/// none of its shapes or cap letters (buttons-page design D5).
/// </summary>
public sealed partial class ControllerDrawing : Canvas
{
    protected override AutomationPeer OnCreateAutomationPeer() => new DrawingAutomationPeer(this);

    private sealed partial class DrawingAutomationPeer(ControllerDrawing owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

        protected override string GetClassNameCore() => nameof(ControllerDrawing);

        protected override IList<AutomationPeer> GetChildrenCore() => [];
    }
}
