using System.Text;

namespace ArchiViewer.Persistence.Interchange;

/// <summary>Lecture et écriture de lignes CSV (guillemets doublés, champs sur plusieurs lignes).</summary>
public static class CsvText
{
    /// <summary>Champ prêt à écrire : entre guillemets s’il contient le séparateur, un guillemet, un saut de ligne ou des espaces au bord.</summary>
    public static string Escape(string value, char separator) =>
        value.IndexOfAny([separator, '"', '\n', '\r']) >= 0 || value.Length > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1]))
            ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : value;

    /// <summary>Séparateur d’après la première ligne : « ; » s’il y figure, sinon « , ».</summary>
    public static char DetectSeparator(string text)
    {
        var end = text.IndexOfAny(['\r', '\n']);
        var header = end < 0 ? text : text[..end];
        return header.Contains(';') ? ';' : header.Contains('\t') ? '\t' : ',';
    }

    /// <summary>Lignes du texte ; les lignes entièrement vides sont ignorées.</summary>
    /// <exception cref="InvalidDataException">Un guillemet n’est pas refermé.</exception>
    public static List<List<string>> Parse(string text, char separator)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        var position = text.Length > 0 && text[0] == '﻿' ? 1 : 0;
        for (; position < text.Length; position++)
        {
            var character = text[position];
            if (quoted)
            {
                if (character != '"')
                    field.Append(character);
                else if (position + 1 < text.Length && text[position + 1] == '"')
                {
                    field.Append('"');
                    position++;
                }
                else
                    quoted = false;
            }
            else if (character == '"' && field.Length == 0)
                quoted = true;
            else if (character == separator)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (character is '\r' or '\n')
            {
                if (character == '\r' && position + 1 < text.Length && text[position + 1] == '\n')
                    position++;
                EndRow(rows, row, field);
                row = [];
            }
            else
                field.Append(character);
        }
        if (quoted)
            throw new InvalidDataException("un guillemet n’est pas refermé.");
        EndRow(rows, row, field);
        return rows;
    }

    private static void EndRow(List<List<string>> rows, List<string> row, StringBuilder field)
    {
        row.Add(field.ToString());
        field.Clear();
        if (row.Any(value => value.Length > 0))
            rows.Add(row);
    }
}
