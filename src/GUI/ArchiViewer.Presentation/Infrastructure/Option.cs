namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Choix proposé dans une liste : valeur et libellé.</summary>
public sealed record Option<T>(T Value, string Label)
{
    public override string ToString() => Label;
}
