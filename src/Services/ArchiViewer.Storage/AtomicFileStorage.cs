using System.Text;

namespace ArchiViewer.Storage;

/// <summary>
/// Écrit dans un fichier temporaire du même dossier, force son écriture sur le disque,
/// puis le renomme en remplaçant la cible. En cas d’erreur, la cible reste intacte.
/// </summary>
public sealed class AtomicFileStorage : IFileStorage
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    public bool Exists(string path) => File.Exists(path);

    public string ReadAllText(string path) => File.ReadAllText(path);

    public byte[] ReadAllBytes(string path) => File.ReadAllBytes(path);

    public void WriteAllText(string path, string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Write(path, stream =>
        {
            var bytes = Utf8WithoutBom.GetBytes(content);
            stream.Write(bytes, 0, bytes.Length);
        });
    }

    public void Write(string path, Action<Stream> write)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(write);

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new IOException($"Le dossier du fichier « {path} » est introuvable.");
        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                write(stream);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            TryDelete(temporaryPath);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
            // Fichier temporaire orphelin : sans conséquence sur la cible.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
