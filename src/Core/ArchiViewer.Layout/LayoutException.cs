namespace ArchiViewer.Layout;

/// <summary>Échec d’une mise en page ; le message est destiné à l’utilisateur.</summary>
public sealed class LayoutException : Exception
{
    public LayoutException(string message) : base(message) { }

    public LayoutException(string message, Exception innerException) : base(message, innerException) { }
}
