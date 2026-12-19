using System.Buffers.Binary;
using System.Text.Json;
using PaperDoll;
using SkiaSharp;

namespace KokoroNui;

public static class Inp
{
    // Re-label already premultiplied channels as straight before PNG encoding.
    // Otherwise the PNG encoder reverses premultiplication.
    public static byte[] Texture(SKBitmap original)
    {
        using var rgba = original.Copy(SKColorType.Rgba8888);
        using var stored = new SKBitmap(rgba.Width, rgba.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        if (rgba.AlphaType == SKAlphaType.Unpremul)
            throw new InvalidDataException("Decode to premultiplied pixels first");
        rgba.GetPixelSpan().CopyTo(stored.GetPixelSpan());
        using var data = stored.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    public static byte[] Encode(object model, IReadOnlyList<byte[]> textures)
    {
        using var stream = new MemoryStream();
        void Number(int n)
        {
            Span<byte> b = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(b, n);
            stream.Write(b);
        }
        var json = JsonSerializer.SerializeToUtf8Bytes(model);
        stream.Write("TRNSRTS\0"u8);
        Number(json.Length);
        stream.Write(json);
        stream.Write("TEX_SECT"u8);
        Number(textures.Count);
        foreach (var png in textures)
        {
            Number(png.Length);
            stream.WriteByte((byte)TextureEncoding.Png);
            stream.Write(png);
        }
        var bytes = stream.ToArray();
        Validate(bytes);
        return bytes;
    }

    public static Puppet Validate(byte[] bytes)
    {
        var puppet = Puppet.Load(bytes);
        if (puppet.Issues.Count != 0)
            throw new InvalidDataException(string.Join(Environment.NewLine, puppet.Issues));
        foreach (var t in puppet.Textures) _ = t.Decode();
        var instance = puppet.CreateInstance();
        instance.Update(0);
        if (instance.DrawList.Count == 0) throw new InvalidDataException("Empty scene");
        return puppet;
    }

    public static byte[] Probe()
    {
        using var pixels = new SKBitmap(32, 32);
        pixels.Erase(new SKColor(240, 80, 40, 128));
        using var canvas = new SKCanvas(pixels);
        using var ink = new SKPaint { Color = new SKColor(15, 88, 95) };
        canvas.DrawRect(0, 0, 16, 16, ink);
        var part = new
        {
            type = "Part", uuid = 2, name = "UV test", textures = new[] { 0 },
            mesh = new
            {
                verts = new[] { 0,0, 32,0, 32,32, 0,32 }, uvs = new[] { 0,0, 1,0, 1,1, 0,1 },
                indices = new[] { 0,1,2, 0,2,3 }
            }
        };
        return Encode(new
        {
            meta = new { name = "KokoroNui probe", version = "0.8.7" },
            nodes = new { type = "Node", name = "Root", uuid = 1, children = new[] { part } }
        }, [Texture(pixels)]);
    }
}
