using System;
using System.Text.Json;

namespace TheLastGate.Saves;

public static class JsonSave
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static byte[] Write<TModel>(int version, TModel model) =>
        JsonSerializer.SerializeToUtf8Bytes(new Envelope<TModel>(version, model), Options);

    public static TModel? Read<TModel>(ReadOnlySpan<byte> bytes, int version) where TModel : class
    {
        try
        {
            return JsonSerializer.Deserialize<Envelope<TModel>>(bytes, Options) is { } envelope
                && envelope.Version == version
                    ? envelope.Data
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record Envelope<TModel>(int Version, TModel? Data);
}
