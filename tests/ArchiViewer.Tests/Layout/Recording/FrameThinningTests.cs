using ArchiViewer.Layout.Recording;

namespace ArchiViewer.Tests.Layout.Recording;

public class FrameThinningTests
{
    private static FrameMark[] Marks(int count, string stage = "Relaxation") =>
        Enumerable.Range(0, count).Select(_ => new FrameMark(stage, false)).ToArray();

    [Fact]
    public void PeuDImages_ToutesGardees()
    {
        Assert.Equal([0, 1, 2], FrameThinning.Select(Marks(3), 5));
    }

    [Fact]
    public void TropDImages_PremiereEtDerniereGardees_AuPlusLeMaximum()
    {
        var kept = FrameThinning.Select(Marks(100), 10);

        Assert.Equal(10, kept.Count);
        Assert.Equal(0, kept[0]);
        Assert.Equal(99, kept[^1]);
        Assert.Equal(kept.Order(), kept);
    }

    [Fact]
    public void ImagesClesEtChangementsDEtape_ToujoursGardes()
    {
        var marks = Marks(100).ToArray();
        marks[37] = new FrameMark("Relaxation", true);
        for (var index = 60; index < 100; index++)
            marks[index] = new FrameMark("Échanges", false);

        var kept = FrameThinning.Select(marks, 6);

        Assert.Contains(37, kept);
        Assert.Contains(60, kept);
        Assert.Contains(0, kept);
        Assert.Contains(99, kept);
        Assert.Equal(6, kept.Count);
    }

    [Fact]
    public void TropDImagesObligatoires_RepartiesRegulierement()
    {
        var marks = Enumerable.Range(0, 50).Select(index => new FrameMark($"Étape {index}", false)).ToArray();

        var kept = FrameThinning.Select(marks, 5);

        Assert.Equal([0, 12, 24, 37, 49], kept);
    }

    [Fact]
    public void Deterministe()
    {
        var marks = Marks(500);
        Assert.Equal(FrameThinning.Select(marks, 60), FrameThinning.Select(marks, 60));
    }
}
