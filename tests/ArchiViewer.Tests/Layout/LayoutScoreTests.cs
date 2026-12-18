using ArchiViewer.Layout;
using ArchiViewer.Layout.Physics.Evaluation;

namespace ArchiViewer.Tests.Layout;

/// <summary>Ordre des fautes de l’optimiseur physique : les liens superposés passent avant tout.</summary>
public sealed class LayoutScoreTests
{
    [Fact]
    public void LiensSuperposes_PassentAvantChevauchementsEtLiensSousUneForme()
    {
        var superposed = new LayoutScore(0, 0, 0, 0, Superposed: 1);
        var faulty = new LayoutScore(Overlaps: 3, EdgesThroughShapes: 4, Crossings: 5, Weighted: 900);

        Assert.True(faulty.IsBetterThan(superposed));
        Assert.Equal(1, superposed.ToCost().SeriousFaults);
    }

    [Fact]
    public void Fautes_LiensSuperposesComparesEnPremier()
    {
        Assert.True(new LayoutFaults(5, 5, 9).IsBetterThan(new LayoutFaults(0, 0, 0, Superposed: 1)));
        Assert.True(new LayoutFaults(0, 0, 2, Superposed: 1).IsBetterThan(new LayoutFaults(1, 0, 0, Superposed: 1)));
    }
}
