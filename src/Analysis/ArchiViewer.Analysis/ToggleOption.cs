namespace ArchiViewer.Analysis;

/// <summary>Case à cocher ; valeur « true » ou « false ».</summary>
public sealed record ToggleOption(string Key, string Label, bool Default) : AnalysisOption(Key, Label)
{
    public override string DefaultValue => Format(Default);

    public override bool IsValid(string? value) => value is "true" or "false";

    public static string Format(bool value) => value ? "true" : "false";
}
