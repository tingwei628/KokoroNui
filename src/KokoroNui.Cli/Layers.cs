using SkiaSharp;
using System.Text.Json;

namespace KokoroNui;

public record Box(int X, int Y, int Width, int Height);
public record Point(float X, float Y);
public record Layer(int Id, string Name, string Texture, Point Position, Point Pivot, Box Bounds,
    int ParentId, int DrawOrder, string Category, int? Mask);
public record Manifest(int Width, int Height, List<Layer> Layers)
{
    public void Check(string dir)
    {
        var ids = new HashSet<int>();
        foreach (var l in Layers)
        {
            var b = l.Bounds;
            if (string.IsNullOrEmpty(l.Name) || l.Name.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_')
                || Path.IsPathRooted(l.Texture) || l.Texture.Split('/', '\\').Contains("..")
                || !ids.Add(l.Id) || l.Id < 10 || l.ParentId is not (2 or 3)
                || b.X < 0 || b.Y < 0 || b.Width > Width - b.X || b.Height > Height - b.Y
                || b.Width < 1 || b.Height < 1 || l.Position != new Point(b.X, b.Y)
                || (l.Mask is int mask && !Layers.Any(m => m.Id == mask && m.DrawOrder < l.DrawOrder && m.Mask == null)))
                throw new InvalidDataException(l.Name);
            using var img = Images.Read(Path.Combine(dir, l.Texture));
            if (img.Width != b.Width || img.Height != b.Height || !img.Pixels.Any(c => c.Alpha > 0))
                throw new InvalidDataException(l.Texture);
        }
        if (Layers.Count == 0 || Layers.DistinctBy(l => l.DrawOrder).Count() != Layers.Count ||
            Layers.DistinctBy(l => l.Name).Count() != Layers.Count) throw new InvalidDataException("Layer collision");
    }
}

public static class Images
{
    public static SKBitmap Read(string path) => SKBitmap.Decode(path) ?? throw new InvalidDataException(path);
    public static SKBitmap Blank(int w = 1024, int h = 1536)
    {
        var b = new SKBitmap(w, h);
        b.Erase(SKColors.Transparent);
        return b;
    }

    public static void Save(SKBitmap bitmap, string path)
    {
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        Write(path, data.ToArray());
    }

    public static void Write(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        if (!File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
            File.WriteAllBytes(path, bytes);
    }

    static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };
    public static void Json<T>(string path, T value, bool pretty = true) =>
        Write(path, JsonSerializer.SerializeToUtf8Bytes(value, pretty ? Pretty : null));
    public static T Load<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllBytes(path))!;

    public static void Compose(Manifest manifest, string dir, string output)
    {
        using var scene = Blank(manifest.Width, manifest.Height);
        using var canvas = new SKCanvas(scene);
        foreach (var l in manifest.Layers.OrderBy(l => l.DrawOrder))
        {
            if (l.Category == "interior") continue;
            using var bitmap = Read(Path.Combine(dir, l.Texture));
            if (l.Mask is int source)
            {
                var s = manifest.Layers.Single(v => v.Id == source);
                using var mask = Read(Path.Combine(dir, s.Texture));
                var pixels = bitmap.Pixels;
                for (int i = 0; i < pixels.Length; i++)
                {
                    int x = i % bitmap.Width + l.Bounds.X - s.Bounds.X, y = i / bitmap.Width + l.Bounds.Y - s.Bounds.Y;
                    if (x < 0 || y < 0 || x >= mask.Width || y >= mask.Height || mask.GetPixel(x, y).Alpha < 128)
                        pixels[i] = SKColors.Transparent;
                }
                bitmap.Pixels = pixels;
            }
            canvas.DrawBitmap(bitmap, l.Position.X, l.Position.Y);
        }
        Save(scene, output);
    }
}
