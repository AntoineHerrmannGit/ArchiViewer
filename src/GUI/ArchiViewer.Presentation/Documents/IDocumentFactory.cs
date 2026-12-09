namespace ArchiViewer.Presentation.Documents;

/// <summary>Crée les documents : chacun reçoit son propre éditeur et ses propres ViewModels.</summary>
public interface IDocumentFactory
{
    DocumentViewModel Create();
}
