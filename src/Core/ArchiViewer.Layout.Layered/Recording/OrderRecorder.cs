namespace ArchiViewer.Layout.Layered.Recording;

/// <summary>
/// Enregistre les ordres des étages essayés par chaque départ de la réduction des croisements. Il ne fait que copier
/// les ordres : la réduction ne change pas.
/// </summary>
internal sealed class OrderRecorder
{
    public const string Initial = "Ordre initial";
    public const string Transposed = "Échanges et tamisage";
    public const string Sweep = "Balayage par médianes";

    private readonly List<List<RecordedOrder>> _starts = [];

    /// <summary>Ordres enregistrés, départ par départ.</summary>
    public IReadOnlyList<IReadOnlyList<RecordedOrder>> Starts => _starts;

    /// <summary>Commence l’enregistrement d’un nouveau départ.</summary>
    public void BeginStart() => _starts.Add([]);

    /// <summary>Enregistre un ordre du départ en cours.</summary>
    public void Record(string stage, List<List<int>> order)
    {
        var start = _starts[^1];
        start.Add(new RecordedOrder(start.Count + 1, stage, order));
    }
}
