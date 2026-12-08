using ArchiViewer.Editing;

namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Termine la fusion d’une saisie de texte dans l’historique après 750 ms sans frappe.</summary>
public sealed class TextInputCoalescer
{
    public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(750);

    private readonly IUiTimer _timer;

    public TextInputCoalescer(DiagramEditor editor, IUiTimerFactory timers)
    {
        _timer = timers.Create(Delay);
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            editor.EndTextInputCoalescing();
        };
    }

    /// <summary>À appeler après chaque frappe enregistrée.</summary>
    public void NotifyTextInput() => _timer.Restart();

    public void Stop() => _timer.Stop();
}
