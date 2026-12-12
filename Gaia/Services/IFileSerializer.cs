using System.Runtime.CompilerServices;
using Gaia.Helpers;

namespace Gaia.Services;

public interface IFileSerializer
{
    string FileExtension { get; }

    ConfiguredValueTaskAwaitable<T?> DeserializeAsync<T>(FileInfo file, CancellationToken ct);
    ConfiguredValueTaskAwaitable SerializeAsync(FileInfo file, object obj, CancellationToken ct);
}

public sealed class FileSerializer : IFileSerializer
{
    public FileSerializer(ISerializer serializer)
    {
        _serializer = serializer;
    }

    public string FileExtension => _serializer.FileExtension;

    public ConfiguredValueTaskAwaitable<T?> DeserializeAsync<T>(FileInfo file, CancellationToken ct)
    {
        return DeserializeCore<T>(file, ct).ConfigureAwait(false);
    }

    public ConfiguredValueTaskAwaitable SerializeAsync(
        FileInfo file,
        object obj,
        CancellationToken ct
    )
    {
        return SerializeCore(file, obj, ct).ConfigureAwait(false);
    }

    private readonly ISerializer _serializer;

    private async ValueTask<T?> DeserializeCore<T>(FileInfo file, CancellationToken ct)
    {
        if (!file.Exists)
        {
            return default;
        }

        await using var stream = file.OpenRead();
        var result = await _serializer.DeserializeAsync<T>(stream, ct);

        return result;
    }

    private async ValueTask SerializeCore(FileInfo file, object obj, CancellationToken ct)
    {
        await using var stream = file.OpenWriteOrCreate();
        await _serializer.SerializeAsync(stream, obj, ct);
    }
}
