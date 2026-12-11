using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace ArchiViewer.UI.Controls.Controls;

/// <summary>
/// Liste d’éléments dont le contenu reste accessible (lecteurs d’écran, UI Automation) : un ItemsControl ordinaire
/// n’expose que des éléments de données vides quand ses gabarits contiennent des boutons.
/// </summary>
public sealed class AccessibleItemsControl : ItemsControl
{
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);
}
