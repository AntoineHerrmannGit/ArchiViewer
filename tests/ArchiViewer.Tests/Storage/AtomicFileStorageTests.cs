using ArchiViewer.Storage;
using ArchiViewer.Tests.Support;

namespace ArchiViewer.Tests.Storage;

public sealed class AtomicFileStorageTests
{
    private readonly AtomicFileStorage _storage = new();

    [Fact]
    public void WriteAllText_EcritEnUtf8SansBomEtRemplace()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.File("a.txt");
        _storage.WriteAllText(path, "premier");
        _storage.WriteAllText(path, "réécrit");

        var bytes = File.ReadAllBytes(path);
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.Equal("réécrit", _storage.ReadAllText(path));
        Assert.Single(Directory.GetFiles(directory.Path));
    }

    [Fact]
    public void Write_ErreurPendantLEcriture_LaisseLaCibleIntacteEtSansTemporaire()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.File("a.txt");
        File.WriteAllText(path, "intact");

        Assert.Throws<InvalidOperationException>(() => _storage.Write(path, stream =>
        {
            stream.WriteByte(1);
            throw new InvalidOperationException("coupure simulée");
        }));

        Assert.Equal("intact", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(directory.Path));
    }

    [Fact]
    public void Exists_EtReadAllBytes()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.File("b.bin");
        Assert.False(_storage.Exists(path));
        _storage.Write(path, stream => stream.Write([1, 2, 3]));
        Assert.True(_storage.Exists(path));
        Assert.Equal(new byte[] { 1, 2, 3 }, _storage.ReadAllBytes(path));
    }
}
