namespace ArchiViewer.Settings;

/// <summary>Égalité par contenu des collections des paramètres.</summary>
internal static class SettingsEquality
{
    public static bool Equal(IReadOnlyDictionary<string, string>? first, IReadOnlyDictionary<string, string>? second) =>
        ReferenceEquals(first, second) ||
        (first is not null && second is not null && first.Count == second.Count &&
         first.All(pair => second.TryGetValue(pair.Key, out var value) && value == pair.Value));

    public static bool Equal(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? first,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? second) =>
        ReferenceEquals(first, second) ||
        (first is not null && second is not null && first.Count == second.Count &&
         first.All(pair => second.TryGetValue(pair.Key, out var value) && Equal(pair.Value, value)));
}
