namespace ArchiViewer.Presentation.Diagram;

/// <summary>
/// Relais d’avancement : le travail publie depuis son fil, l’application a lieu sur le fil qui a créé le relais
/// (celui de l’interface), dans l’ordre de publication. Sans contexte de synchronisation (tests), l’application est
/// immédiate.
/// </summary>
public sealed class BusyProgressReporter(Action<BusyProgress> apply) : IProgress<BusyProgress>
{
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;

    public void Report(BusyProgress value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (_context is null)
            apply(value);
        else
            _context.Post(_ => apply(value), null);
    }
}
