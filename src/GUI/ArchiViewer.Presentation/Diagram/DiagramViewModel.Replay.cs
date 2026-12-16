using ArchiViewer.Presentation.Replay;

namespace ArchiViewer.Presentation.Diagram;

/// <summary>
/// Relecture de la dernière optimisation de l’onglet : l’enregistrement gardé, et la relecture ouverte par-dessus le
/// diagramme.
/// </summary>
public sealed partial class DiagramViewModel
{
    private RecordedOptimization? _lastOptimization;
    private ReplaySession? _replay;
    private LiveCostCurves? _liveCurves;

    /// <summary>Courbes en direct de l’optimisation en cours, sous le voile « occupé », ou null.</summary>
    public LiveCostCurves? LiveCurves
    {
        get => _liveCurves;
        set => SetProperty(ref _liveCurves, value);
    }

    /// <summary>Dernière optimisation enregistrée, remplacée par la suivante, oubliée à la fermeture de l’onglet.</summary>
    public RecordedOptimization? LastOptimization
    {
        get => _lastOptimization;
        set => SetProperty(ref _lastOptimization, value);
    }

    /// <summary>Relecture ouverte, ou null.</summary>
    public ReplaySession? Replay
    {
        get => _replay;
        private set
        {
            if (SetProperty(ref _replay, value))
                OnPropertyChanged(nameof(IsReplaying));
        }
    }

    /// <summary>Vrai pendant une relecture : la vue la montre à la place du diagramme.</summary>
    public bool IsReplaying => _replay is not null;

    /// <summary>Ouvre une relecture (et ferme la précédente) ; « Fermer » dans le lecteur la referme.</summary>
    public void OpenReplay(ReplaySession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        CloseReplay();
        session.Player.Closed += OnReplayClosed;
        Replay = session;
    }

    /// <summary>Ferme la relecture ouverte, s’il y en a une.</summary>
    public void CloseReplay()
    {
        if (_replay is not { } session)
            return;
        session.Player.Closed -= OnReplayClosed;
        Replay = null;
        session.Dispose();
    }

    private void OnReplayClosed(object? sender, EventArgs e) => CloseReplay();
}
