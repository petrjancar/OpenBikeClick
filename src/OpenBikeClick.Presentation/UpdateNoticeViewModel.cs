using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenBikeClick.Core.Updates;

namespace OpenBikeClick.Presentation;

/// <summary>
/// The update notice at the bottom of the window (update-notice spec, design D4): shown once per run,
/// closed by the user, with a button that opens the release page.
/// </summary>
public sealed class UpdateNoticeViewModel : ObservableObject
{
    private readonly IAppActions _actions;
    private AvailableUpdate? _update;
    private bool _isOpen;

    public UpdateNoticeViewModel(IAppActions actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        _actions = actions;
        ViewReleaseCommand = new RelayCommand(ViewRelease, () => _update is not null);
    }

    /// <summary>Whether the notice is shown; the notice's close button sets it to false.</summary>
    public bool IsOpen
    {
        get => _isOpen;
        set => SetProperty(ref _isOpen, value);
    }

    public string Message { get; private set; } = "";

    public IRelayCommand ViewReleaseCommand { get; }

    /// <summary>Opens the notice for <paramref name="update"/>; ignored once a notice was shown in this run.</summary>
    public void Show(AvailableUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (_update is not null)
        {
            return;
        }

        _update = update;
        Message = update.IsPrerelease
            ? $"OpenBikeClick {update.Version} is available. This is a pre-release."
            : $"OpenBikeClick {update.Version} is available.";
        OnPropertyChanged(nameof(Message));
        ViewReleaseCommand.NotifyCanExecuteChanged();
        IsOpen = true;
    }

    private void ViewRelease()
    {
        if (_update is { } update)
        {
            _actions.OpenWebPage(update.PageUrl);
        }
    }
}
