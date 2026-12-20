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

    public static byte[] Encode(object model, IReadOnlyList<byte[]> textures) => Encode(model, textures, out _);

    public static byte[] Encode(object model, IReadOnlyList<byte[]> textures, out Puppet puppet)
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
        puppet = Validate(bytes);
        return bytes;
    }

    public static Puppet Validate(byte[] bytes)
    {
        var puppet = Puppet.Load(bytes);
        if (puppet.Issues.Count != 0)
            throw new InvalidDataException(string.Join(Environment.NewLine, puppet.Issues));
        var ids = new HashSet<uint>();
        foreach (var t in puppet.Textures)
        {
            var pixel = t.Decode().Rgba;
            for (int i = 0; i < pixel.Length; i += 4)
                if (Math.Max(pixel[i], Math.Max(pixel[i + 1], pixel[i + 2])) > pixel[i + 3])
                    throw new InvalidDataException($"Unpremultiplied texture {t.Index}");
        }
        foreach (var node in puppet.Nodes)
        {
            if (!ids.Add(node.Uuid)) throw new InvalidDataException("Duplicate UUID");
            if (node is not Part part) continue;
            if (part.TextureSlots.Count == 0 || part.TextureSlots[0] is not int slot ||
                (uint)slot >= puppet.Textures.Count || part.Masks.Any(m => m.SourceUuid == part.Uuid ||
                !puppet.TryGetNode(m.SourceUuid, out var source) || source is not Drawable))
                throw new InvalidDataException($"Invalid texture or mask for {part.Name}");
            var mesh = part.Mesh;
            new Mesh(mesh.Vertices.ToArray().SelectMany(p => new[] { p.X, p.Y }).ToArray(),
                mesh.Uvs.ToArray().SelectMany(p => new[] { p.X, p.Y }).ToArray(),
                mesh.Indices.ToArray().Select(i => (int)i).ToArray()).Check();
        }
        foreach (var p in puppet.Parameters)
        {
            if (!ids.Add(p.Uuid) || p.Min.X >= p.Max.X || p.Defaults.X < p.Min.X || p.Defaults.X > p.Max.X)
                throw new InvalidDataException($"Invalid parameter {p.Name}");
            for (int axis = 0; axis < 2; axis++)
            {
                var knots = p.GetAxisPoints(axis);
                if (knots.Length == 0 || knots[0] != 0 || (knots.Length > 1 && knots[^1] != 1))
                    throw new InvalidDataException($"Invalid axis {p.Name}");
                for (int k = 1; k < knots.Length; k++)
                    if (!(knots[k] > knots[k - 1])) throw new InvalidDataException($"Unordered knots {p.Name}");
            }
            foreach (var b in p.Bindings)
            {
                if (!puppet.TryGetNode(b.TargetUuid, out var target) ||
                    b.XCount != p.GetAxisPointCount(0) || b.YCount != p.GetAxisPointCount(1))
                    throw new InvalidDataException($"Invalid binding {p.Name}");
                for (int x = 0; x < b.XCount; x++)
                    for (int y = 0; y < b.YCount; y++)
                        if (!b.IsSet(x, y) || b is DeformBinding d &&
                            (target is not Drawable draw || d.GetOffsets(x, y).Length != draw.Mesh.Vertices.Length))
                            throw new InvalidDataException($"Incomplete keyform {p.Name}");
            }
        }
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
            type = "Part",
            uuid = 2,
            name = "UV test",
            textures = new[] { 0 },
            mesh = new
            {
                verts = new[] { 0, 0, 32, 0, 32, 32, 0, 32 },
                uvs = new[] { 0, 0, 1, 0, 1, 1, 0, 1 },
                indices = new[] { 0, 1, 2, 0, 2, 3 }
            }
        };
        return Encode(new
        {
            meta = new { name = "KokoroNui probe", version = "0.8.7" },
            nodes = new { type = "Node", name = "Root", uuid = 1, children = new[] { part } }
        }, [Texture(pixels)]);
    }
}
