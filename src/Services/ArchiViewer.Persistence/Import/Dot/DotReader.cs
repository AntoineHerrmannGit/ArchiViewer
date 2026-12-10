namespace ArchiViewer.Persistence.Import.Dot;

/// <summary>
/// Analyse syntaxique DOT : graphe (strict, graph ou digraph), attributs du graphe, des nœuds et des arêtes par
/// défaut (portée des sous-graphes respectée), nœuds, chaînes d’arêtes « a -&gt; b -&gt; c », sous-graphes comme
/// extrémités, ports ignorés. Seul le premier graphe du fichier est lu.
/// </summary>
public sealed class DotReader
{
    private readonly List<DotToken> _tokens;
    private int _position;
    private DotGraph _graph = null!;

    private DotReader(List<DotToken> tokens) => _tokens = tokens;

    /// <exception cref="InvalidDataException">Le texte n’est pas un graphe DOT.</exception>
    public static DotGraph Read(string text) => new DotReader(DotTokenizer.Tokenize(text)).ReadGraph();

    private DotToken? Current => _position < _tokens.Count ? _tokens[_position] : null;

    private DotGraph ReadGraph()
    {
        if (Current?.IsKeyword("strict") == true)
            _position++;
        var directed = Current?.IsKeyword("digraph") == true;
        if (!directed && Current?.IsKeyword("graph") != true)
            throw Error("« graph » ou « digraph » attendu au début du fichier");
        _position++;
        string? name = null;
        if (Current is { IsId: true } id)
        {
            name = id.Text;
            _position++;
        }

        _graph = new DotGraph(directed, name);
        Expect("{");
        ReadStatements(new DotScope(), cluster: null);
        Expect("}");
        return _graph;
    }

    /// <summary>Lit les instructions jusqu’à « } » ; renvoie les nœuds cités (pour un sous-graphe extrémité d’arête).</summary>
    private List<string> ReadStatements(DotScope scope, string? cluster)
    {
        var members = new List<string>();
        while (Current is { } token && !token.IsSymbol("}"))
        {
            if (token.IsSymbol(";"))
            {
                _position++;
                continue;
            }
            if (token.IsKeyword("graph") || token.IsKeyword("node") || token.IsKeyword("edge"))
            {
                _position++;
                var attributes = ReadAttributes();
                var target = token.IsKeyword("graph") ? (cluster is null ? _graph.Attributes : null)
                    : token.IsKeyword("node") ? scope.Node : scope.Edge;
                if (target is not null)
                    foreach (var (key, value) in attributes)
                        target[key] = value;
                continue;
            }
            if (token.IsId && _position + 1 < _tokens.Count && _tokens[_position + 1].IsSymbol("="))
            {
                _position += 2;
                var value = ReadId("valeur");
                if (cluster is null)
                    _graph.Attributes[token.Text] = value;
                continue;
            }

            var operand = ReadOperand(scope, cluster);
            members.AddRange(operand);
            if (Current is { } next && (next.IsSymbol("->") || next.IsSymbol("--")))
            {
                var chain = new List<List<string>> { operand };
                while (Current is { } op && (op.IsSymbol("->") || op.IsSymbol("--")))
                {
                    _position++;
                    var right = ReadOperand(scope, cluster);
                    members.AddRange(right);
                    chain.Add(right);
                }
                var attributes = new Dictionary<string, DotToken>(scope.Edge, StringComparer.OrdinalIgnoreCase);
                foreach (var (key, value) in ReadAttributes())
                    attributes[key] = value;
                for (var index = 0; index + 1 < chain.Count; index++)
                    foreach (var from in chain[index])
                        foreach (var to in chain[index + 1])
                            _graph.Edges.Add(new DotEdge(from, to, new Dictionary<string, DotToken>(attributes, StringComparer.OrdinalIgnoreCase)));
            }
            else if (operand.Count == 1 && !_lastOperandWasSubgraph)
            {
                foreach (var (key, value) in ReadAttributes())
                    _graph.NodesById[operand[0]].Attributes[key] = value;
            }
        }
        return members;
    }

    private bool _lastOperandWasSubgraph;

    /// <summary>Extrémité : un nœud (créé s’il est nouveau) ou un sous-graphe (tous ses nœuds).</summary>
    private List<string> ReadOperand(DotScope scope, string? cluster)
    {
        if (Current is { } token && (token.IsKeyword("subgraph") || token.IsSymbol("{")))
        {
            string? name = null;
            if (token.IsKeyword("subgraph"))
            {
                _position++;
                if (Current is { IsId: true } id)
                {
                    name = id.Text;
                    _position++;
                }
            }
            Expect("{");
            var inner = name is not null && name.StartsWith("cluster", StringComparison.OrdinalIgnoreCase) ? name : cluster;
            var members = ReadStatements(scope.Copy(), inner);
            Expect("}");
            _lastOperandWasSubgraph = true;
            return members.Distinct().ToList();
        }

        var nodeId = ReadId("nœud").Text;
        if (Current?.IsSymbol(":") == true)
        {
            _position++;
            ReadId("port");
            if (Current?.IsSymbol(":") == true)
            {
                _position++;
                ReadId("port");
            }
        }
        if (!_graph.NodesById.TryGetValue(nodeId, out var node))
        {
            node = new DotNode(nodeId, new Dictionary<string, DotToken>(scope.Node, StringComparer.OrdinalIgnoreCase));
            _graph.NodesById[nodeId] = node;
            _graph.Nodes.Add(node);
        }
        // Le groupe le plus intérieur l’emporte : un nœud cité dans un « cluster » y appartient.
        if (cluster is not null && node.Cluster is null)
            node.Cluster = cluster;
        _lastOperandWasSubgraph = false;
        return [nodeId];
    }

    private Dictionary<string, DotToken> ReadAttributes()
    {
        var attributes = new Dictionary<string, DotToken>(StringComparer.OrdinalIgnoreCase);
        while (Current?.IsSymbol("[") == true)
        {
            _position++;
            while (Current is { } token && !token.IsSymbol("]"))
            {
                if (token.IsSymbol(",") || token.IsSymbol(";"))
                {
                    _position++;
                    continue;
                }
                var key = ReadId("attribut").Text;
                if (Current?.IsSymbol("=") == true)
                {
                    _position++;
                    attributes[key] = ReadId("valeur");
                }
                else
                    attributes[key] = new DotToken(DotTokenKind.Word, "true", token.Line);
            }
            Expect("]");
        }
        return attributes;
    }

    private DotToken ReadId(string what)
    {
        if (Current is not { IsId: true } token)
            throw Error($"{what} attendu");
        _position++;
        return token;
    }

    private void Expect(string symbol)
    {
        if (Current?.IsSymbol(symbol) != true)
            throw Error($"« {symbol} » attendu");
        _position++;
    }

    private InvalidDataException Error(string message) =>
        new(Current is { } token ? $"ligne {token.Line} : {message} (trouvé « {token.Text} »)." : $"{message} (fin du fichier atteinte).");
}
