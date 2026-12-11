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
    private double _busyFraction;
    private bool _isBusyProgressIndeterminate = true;
    private string _busyDetail = string.Empty;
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

    /// <summary>Part du travail effectuée, de 0 à 1 (sans objet si <see cref="IsBusyProgressIndeterminate"/>).</summary>
    public double BusyFraction
    {
        get => _busyFraction;
        private set => SetProperty(ref _busyFraction, value);
    }

    /// <summary>Vrai tant que le travail ne publie pas sa part effectuée : la barre est indéterminée.</summary>
    public bool IsBusyProgressIndeterminate
    {
        get => _isBusyProgressIndeterminate;
        private set => SetProperty(ref _isBusyProgressIndeterminate, value);
    }

    /// <summary>Ligne de détail sous la barre (par exemple « Croisements de liens : 14 → 6 »), ou chaîne vide.</summary>
    public string BusyDetail
    {
        get => _busyDetail;
        private set
        {
            if (SetProperty(ref _busyDetail, value))
                OnPropertyChanged(nameof(HasBusyDetail));
        }
    }

    public bool HasBusyDetail => _busyDetail.Length > 0;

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
    public Task<T> RunExclusiveAsync<T>(string title, Func<CancellationToken, T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        return RunExclusiveAsync(title, (token, _) => work(token));
    }

    /// <summary>
    /// Comme <see cref="RunExclusiveAsync{T}(string, Func{CancellationToken, T})"/>, avec un avancement que le
    /// travail publie depuis son fil ; il est affiché sur le fil de l’interface. Un avancement qui arrive après la
    /// fin du travail est ignoré.
    /// </summary>
    /// <exception cref="OperationCanceledException">Le travail a été annulé.</exception>
    public async Task<T> RunExclusiveAsync<T>(string title, Func<CancellationToken, IProgress<BusyProgress>, T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (IsBusy)
            throw new InvalidOperationException("Un traitement est déjà en cours sur ce diagramme.");

        FinishTitleEdit(commit: true);
        using var cancellation = new CancellationTokenSource();
        var progress = new BusyProgressReporter(update =>
        {
            if (ReferenceEquals(_background, cancellation))
                ShowProgress(update);
        });
        _background = cancellation;
        BusyTitle = title;
        ShowProgress(new BusyProgress(null, string.Empty));
        RaiseBusyChanged();
        try
        {
            return await Task.Run(() => work(cancellation.Token, progress), cancellation.Token);
        }
        finally
        {
            _background = null;
            RaiseBusyChanged();
        }
    }

    private void ShowProgress(BusyProgress progress)
    {
        IsBusyProgressIndeterminate = progress.Fraction is null;
        BusyFraction = progress.Fraction ?? 0;
        BusyDetail = progress.Detail;
    }

    private void RaiseBusyChanged()
    {
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(IsEditable));
        CancelBackgroundWorkCommand.NotifyCanExecuteChanged();
    }
}
