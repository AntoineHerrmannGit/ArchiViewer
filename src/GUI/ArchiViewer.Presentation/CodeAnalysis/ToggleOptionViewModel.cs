using ArchiViewer.Analysis;

namespace ArchiViewer.Presentation.CodeAnalysis;

/// <summary>Case à cocher.</summary>
public sealed class ToggleOptionViewModel(ToggleOption option, bool isChecked) : AnalysisOptionViewModel(option)
{
    private bool _isChecked = isChecked;

    public bool IsChecked
    {
        get => _isChecked;
        set => SetProperty(ref _isChecked, value);
    }

    public override string Value => ToggleOption.Format(IsChecked);
}
