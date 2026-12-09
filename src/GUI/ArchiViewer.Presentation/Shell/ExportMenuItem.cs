using CommunityToolkit.Mvvm.Input;

namespace ArchiViewer.Presentation.Shell;

/// <summary>Élément du menu « Exporter ».</summary>
public sealed record ExportMenuItem(string Header, RelayCommand Command);
