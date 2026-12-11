using ArchiViewer.Domain.Diagrams;
using ArchiViewer.Persistence.Interchange;

namespace ArchiViewer.Persistence.Import;

/// <summary>
/// Import CSV : le fichier exporté par ArchiViewer (colonne « type »), ou un tableau minimal venu d’un tableur.
/// <list type="bullet">
/// <item>Séparateur « ; », « , » ou tabulation, reconnu sur la première ligne ; en-têtes sans tenir compte de la
/// casse ni des accents, noms français usuels acceptés (« Titre », « Cible », « Libellé »…).</item>
/// <item>Sans colonne « type », une ligne qui a une source et une cible est un lien, les autres sont des formes.</item>
/// <item>Un lien désigne ses formes par identifiant, sinon par titre ; une forme inconnue est créée.</item>
/// <item>Une cellule vide garde la valeur par défaut (texte vide pour un texte) ; une forme sans position est posée en
/// grille.</item>
/// </list>
/// </summary>
public sealed class CsvDiagramImporter : IDiagramImporter
{
    public string Id => "csv";
    public string FormatName => "CSV";
    public string FileFilter => CsvFormat.FileFilter;
    public int Order => 30;

    public DiagramImport Import(string text)
    {
        var rows = CsvText.Parse(text, CsvText.DetectSeparator(text));
        if (rows.Count == 0)
            throw new InvalidDataException("le fichier est vide.");

        var header = rows[0].Select(CsvFormat.NormalizeColumn).ToArray();
        var column = header.Select((name, position) => (name, position))
            .GroupBy(pair => pair.name).ToDictionary(group => group.Key, group => group.First().position);
        if (!column.ContainsKey("title") && !column.ContainsKey(CsvFormat.SourceColumn))
            throw new InvalidDataException("aucune colonne « title » (ou « Titre ») ni « source » : ce tableau ne décrit pas un diagramme.");

        var document = new DiagramDocument();
        var ids = new ForeignIds();
        var byTitle = new Dictionary<string, DiagramNode>(StringComparer.CurrentCultureIgnoreCase);
        var unplaced = new HashSet<Guid>();
        var edgeRows = new List<(int Line, string[] Cells)>();

        for (var line = 1; line < rows.Count; line++)
        {
            var cells = rows[line].Concat(Enumerable.Repeat(string.Empty, Math.Max(0, header.Length - rows[line].Count))).ToArray();
            string Cell(string name) => column.TryGetValue(name, out var position) ? cells[position].Trim() : string.Empty;

            var type = Cell(CsvFormat.TypeColumn) is { Length: > 0 } declared
                ? CsvFormat.NormalizeType(declared) ?? throw new InvalidDataException($"ligne {line + 1} : type « {declared} » inconnu (diagramme, forme ou lien).")
                : Cell(CsvFormat.SourceColumn).Length > 0 && Cell(CsvFormat.TargetColumn).Length > 0 ? CsvFormat.EdgeType : CsvFormat.NodeType;

            switch (type)
            {
                case CsvFormat.DocumentType:
                    Apply(document, InterchangeProperties.Document, column, cells, line);
                    break;
                case CsvFormat.NodeType:
                    var foreignId = Cell(CsvFormat.IdColumn);
                    if (foreignId.Length > 0 && ids.Contains(foreignId))
                        throw new InvalidDataException($"ligne {line + 1} : la forme « {foreignId} » est déclarée deux fois.");
                    var node = new DiagramNode { Id = foreignId.Length > 0 ? ids.Get(foreignId) : Guid.NewGuid() };
                    var found = Apply(node, InterchangeProperties.Node, column, cells, line);
                    if (!found.Contains("x") || !found.Contains("y"))
                        unplaced.Add(node.Id);
                    document.Nodes.Add(node);
                    byTitle.TryAdd(node.Title, node);
                    break;
                default:
                    edgeRows.Add((line, cells));
                    break;
            }
        }

        foreach (var (line, cells) in edgeRows)
        {
            string Cell(string name) => column.TryGetValue(name, out var position) ? cells[position].Trim() : string.Empty;
            var foreignId = Cell(CsvFormat.IdColumn);
            var edge = new DiagramEdge
            {
                Id = foreignId.Length > 0 && Guid.TryParse(foreignId, out var guid) ? guid : Guid.NewGuid(),
                SourceId = Resolve(Cell(CsvFormat.SourceColumn), line, document, ids, byTitle, unplaced),
                TargetId = Resolve(Cell(CsvFormat.TargetColumn), line, document, ids, byTitle, unplaced)
            };
            Apply(edge, InterchangeProperties.Edge, column, cells, line);
            document.Edges.Add(edge);
        }

        return new DiagramImport(document, ImportPlacement.Place(document, unplaced));
    }

    /// <summary>Forme désignée par son identifiant, sinon par son titre ; créée si elle n’existe pas.</summary>
    private static Guid Resolve(string reference, int line, DiagramDocument document, ForeignIds ids,
        Dictionary<string, DiagramNode> byTitle, HashSet<Guid> unplaced)
    {
        if (reference.Length == 0)
            throw new InvalidDataException($"ligne {line + 1} : le lien n’a pas de source ou de cible.");
        if (ids.Contains(reference))
            return ids.Get(reference);
        if (byTitle.TryGetValue(reference, out var named))
            return named.Id;

        var node = new DiagramNode { Title = reference };
        document.Nodes.Add(node);
        byTitle[reference] = node;
        unplaced.Add(node.Id);
        return node.Id;
    }

    /// <summary>Applique les cellules des colonnes reconnues ; renvoie les noms d’échange renseignés.</summary>
    private static HashSet<string> Apply(object target, IReadOnlyList<InterchangeProperty> properties,
        Dictionary<string, int> column, string[] cells, int line)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in properties)
        {
            if (!column.TryGetValue(property.Name.ToLowerInvariant(), out var position))
                continue;
            var value = cells[position];
            if (value.Length == 0 && property.AcceptsNull)
            {
                property.Set(target, property.Type == typeof(List<DiagramPoint>) ? new List<DiagramPoint>() : null);
                continue;
            }
            if (value.Length == 0 && property.Type.IsValueType)
                continue; // Cellule vide : valeur par défaut.

            try
            {
                property.Set(target, InterchangeText.Parse(property.Type == typeof(string) ? value : value.Trim(), property.Type));
            }
            catch (Exception exception) when (exception is FormatException or OverflowException or NotSupportedException)
            {
                throw new InvalidDataException($"ligne {line + 1}, colonne « {property.Name} » : valeur « {value} » illisible.", exception);
            }
            if (value.Length > 0)
                found.Add(property.Name);
        }
        return found;
    }
}
