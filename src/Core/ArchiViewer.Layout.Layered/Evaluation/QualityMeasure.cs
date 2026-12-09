namespace ArchiViewer.Layout.Layered.Evaluation;

/// <summary>Défauts d’une disposition : croisements de liens, chevauchements de formes, liens passant sous une forme.</summary>
internal sealed record QualityMeasure(int Crossings, int Overlaps, int EdgesThroughShapes);
