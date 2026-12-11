using ArchiViewer.Layout;
using ArchiViewer.Presentation.Diagram;

namespace ArchiViewer.Presentation.Toolbox;

/// <summary>Traduit l’avancement d’un moteur de mise en page en avancement affiché (fraction et défauts).</summary>
public sealed class LayoutProgressReporter(IProgress<BusyProgress> target) : IProgress<LayoutProgress>
{
    public void Report(LayoutProgress value)
    {
        ArgumentNullException.ThrowIfNull(value);
        target.Report(new BusyProgress(Math.Clamp(value.Fraction, 0, 1), LayoutCommand.DescribeProgress(value)));
    }
}
