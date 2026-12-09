namespace ArchiViewer.Presentation.Infrastructure;

/// <summary>Polices installées.</summary>
public interface IFontCatalog
{
    /// <summary>Noms des polices, triés.</summary>
    IReadOnlyList<string> FontFamilies { get; }
}
