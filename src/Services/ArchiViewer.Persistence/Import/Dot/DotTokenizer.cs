using System.Text;

namespace ArchiViewer.Persistence.Import.Dot;

/// <summary>Analyse lexicale du langage DOT de Graphviz (commentaires //, /* */ et # ignorés).</summary>
public static class DotTokenizer
{
    /// <exception cref="InvalidDataException">Chaîne non refermée ou caractère inattendu.</exception>
    public static List<DotToken> Tokenize(string text)
    {
        var tokens = new List<DotToken>();
        var line = 1;
        var position = 0;
        var lineStart = true;
        while (position < text.Length)
        {
            var character = text[position];
            if (character == '\n')
            {
                line++;
                position++;
                lineStart = true;
                continue;
            }
            if (char.IsWhiteSpace(character))
            {
                position++;
                continue;
            }
            if (character == '#' && lineStart)
            {
                while (position < text.Length && text[position] != '\n')
                    position++;
                continue;
            }
            lineStart = false;
            if (character == '/' && position + 1 < text.Length && text[position + 1] == '/')
            {
                while (position < text.Length && text[position] != '\n')
                    position++;
                continue;
            }
            if (character == '/' && position + 1 < text.Length && text[position + 1] == '*')
            {
                var end = text.IndexOf("*/", position + 2, StringComparison.Ordinal);
                if (end < 0)
                    throw new InvalidDataException($"ligne {line} : commentaire non refermé.");
                line += text.AsSpan(position, end - position).Count('\n');
                position = end + 2;
                continue;
            }
            if (character == '"')
            {
                var value = ReadQuoted(text, ref position, ref line);
                if (tokens.Count >= 2 && tokens[^1].IsSymbol("+") && tokens[^2].Kind == DotTokenKind.Quoted)
                {
                    tokens.RemoveAt(tokens.Count - 1);
                    tokens[^1] = tokens[^1] with { Text = tokens[^1].Text + value };
                }
                else
                    tokens.Add(new DotToken(DotTokenKind.Quoted, value, line));
                continue;
            }
            if (character == '<')
            {
                tokens.Add(new DotToken(DotTokenKind.Html, ReadHtml(text, ref position, ref line), line));
                continue;
            }
            if (character == '-' && position + 1 < text.Length && text[position + 1] is '>' or '-')
            {
                tokens.Add(new DotToken(DotTokenKind.Symbol, text.Substring(position, 2), line));
                position += 2;
                continue;
            }
            if ("{}[]=;,:+".Contains(character))
            {
                tokens.Add(new DotToken(DotTokenKind.Symbol, character.ToString(), line));
                position++;
                continue;
            }
            if (IsWordCharacter(character) || character is '-' or '.')
            {
                var start = position;
                position++;
                while (position < text.Length && (IsWordCharacter(text[position]) || text[position] == '.'))
                    position++;
                tokens.Add(new DotToken(DotTokenKind.Word, text[start..position], line));
                continue;
            }
            throw new InvalidDataException($"ligne {line} : caractère « {character} » inattendu.");
        }
        return tokens;
    }

    private static bool IsWordCharacter(char character) => char.IsLetterOrDigit(character) || character == '_' || character > 127;

    /// <summary>Chaîne entre guillemets : seul \" est traduit ; les autres barres obliques restent (échappements de libellé).</summary>
    private static string ReadQuoted(string text, ref int position, ref int line)
    {
        var startLine = line;
        var builder = new StringBuilder();
        position++;
        while (position < text.Length)
        {
            var character = text[position];
            if (character == '"')
            {
                position++;
                return builder.ToString();
            }
            if (character == '\\' && position + 1 < text.Length)
            {
                var next = text[position + 1];
                if (next == '"')
                    builder.Append('"');
                else if (next is '\n')
                    line++; // Ligne coupée par « \ » : ignorée.
                else if (next is '\r')
                {
                    if (position + 2 < text.Length && text[position + 2] == '\n')
                        position++;
                    line++;
                }
                else
                    builder.Append('\\').Append(next);
                position += 2;
                continue;
            }
            if (character == '\n')
                line++;
            builder.Append(character);
            position++;
        }
        throw new InvalidDataException($"ligne {startLine} : chaîne non refermée.");
    }

    private static string ReadHtml(string text, ref int position, ref int line)
    {
        var startLine = line;
        var depth = 0;
        var start = position;
        while (position < text.Length)
        {
            var character = text[position++];
            if (character == '\n')
                line++;
            else if (character == '<')
                depth++;
            else if (character == '>' && --depth == 0)
                return text[(start + 1)..(position - 1)];
        }
        throw new InvalidDataException($"ligne {startLine} : libellé HTML non refermé.");
    }
}
