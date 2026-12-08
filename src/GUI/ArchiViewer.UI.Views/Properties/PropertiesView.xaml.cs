using System.Windows;
using System.Windows.Controls;
using ArchiViewer.Presentation.Properties;

namespace ArchiViewer.UI.Views.Properties;

/// <summary>Panneau des propriétés (lié à PropertiesViewModel).</summary>
public partial class PropertiesView : UserControl
{
    private PropertiesViewModel? _properties;

    public PropertiesView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_properties is not null)
            _properties.FocusTitleRequested -= OnFocusTitleRequested;
        _properties = e.NewValue as PropertiesViewModel;
        if (_properties is not null)
            _properties.FocusTitleRequested += OnFocusTitleRequested;
    }

    private void OnFocusTitleRequested(object? sender, EventArgs e)
    {
        TitleInput.Focus();
        TitleInput.SelectAll();
    }
}
