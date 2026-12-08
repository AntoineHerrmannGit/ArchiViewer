namespace ArchiViewer.Domain.Styling;

/// <summary>Famille de la palette : un nom et cinq teintes, de la plus claire (100) à la plus foncée (500).</summary>
public sealed record ColorFamily(string Name, IReadOnlyList<ColorEnum> Shades)
{
    /// <summary>Teinte choisie quand on clique sur la famille (la teinte 300).</summary>
    public ColorEnum DefaultShade => Shades[2];

    /// <summary>Nom accessible d’une teinte, par exemple « Rouge 300 ».</summary>
    public string GetShadeName(int index) => $"{Name} {100 + index * 100}";
}
