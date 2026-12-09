using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>
/// Travail en arrière-plan sur le diagramme (optimisation…). Pendant ce travail, le diagramme est « occupé » :
/// la vue le grise et le rend immuable, mais le reste de l’application (autres onglets, menus) reste utilisable.
/// Le travail s’exécute hors du fil de l’interface et ne doit jamais toucher au document vivant : il reçoit une copie.
/// </summary>
public sealed partial class DiagramViewModel
{
    private CancellationTokenSource? _background;
    private string _busyTitle = string.Empty;
    private RelayCommand? _cancelBackgroundWorkCommand;

    /// <summary>Vrai pendant un travail en arrière-plan : aucune modification n’est permise.</summary>
    public bool IsBusy => _background is not null;

    /// <summary>Inverse de <see cref="IsBusy"/>, pour les liaisons de la vue.</summary>
    public bool IsEditable => !IsBusy;

    /// <summary>Nom du travail en cours, affiché sous l’animation.</summary>
    public string BusyTitle
    {
        get => _busyTitle;
        private set => SetProperty(ref _busyTitle, value);
    }

    /// <summary>Vrai une fois l’onglet fermé : un travail qui se termine ensuite n’applique rien.</summary>
    public bool IsReleased { get; private set; }

    public RelayCommand CancelBackgroundWorkCommand =>
        _cancelBackgroundWorkCommand ??= new RelayCommand(CancelBackgroundWork, () => IsBusy);

    /// <summary>Demande l’arrêt du travail en cours (sans effet s’il n’y en a pas).</summary>
    public void CancelBackgroundWork() => _background?.Cancel();

    /// <summary>
    /// Exécute <paramref name="work"/> sur un fil de travail ; le diagramme reste occupé jusqu’à la fin.
    /// La suite (après <c>await</c>) revient sur le fil de l’interface.
    /// </summary>
    /// <exception cref="OperationCanceledException">Le travail a été annulé.</exception>
    public async Task<T> RunExclusiveAsync<T>(string title, Func<CancellationToken, T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (IsBusy)
            throw new InvalidOperationException("Un traitement est déjà en cours sur ce diagramme.");

        FinishTitleEdit(commit: true);
        using var cancellation = new CancellationTokenSource();
        _background = cancellation;
        BusyTitle = title;
        RaiseBusyChanged();
        try
        {
            return await Task.Run(() => work(cancellation.Token), cancellation.Token);
        }
        finally
        {
            _background = null;
            RaiseBusyChanged();
        }
    }

    private void RaiseBusyChanged()
    {
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(IsEditable));
        CancelBackgroundWorkCommand.NotifyCanExecuteChanged();
    }
}
