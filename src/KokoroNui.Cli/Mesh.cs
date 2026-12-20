using System.Security.Cryptography;
using SkiaSharp;

namespace KokoroNui;

public record Mesh(float[] verts, float[] uvs, int[] indices)
{
    public void Check()
    {
        if (verts.Length % 2 != 0 || verts.Length != uvs.Length || verts.Length > 131072 ||
            indices.Length % 3 != 0 || indices.Length == 0 || verts.Any(v => !float.IsFinite(v)) ||
            uvs.Any(v => !float.IsFinite(v) || v < 0 || v > 1) || indices.Any(v => v < 0 || v >= verts.Length / 2))
            throw new InvalidDataException("Invalid mesh arrays");
        var edges = new HashSet<(int, int)>();
        for (int i = 0; i < indices.Length; i += 3)
        {
            int a = indices[i] * 2, b = indices[i + 1] * 2, c = indices[i + 2] * 2;
            float area = (verts[b] - verts[a]) * (verts[c + 1] - verts[a + 1]) - (verts[c] - verts[a]) * (verts[b + 1] - verts[a + 1]);
            if (area <= 0 || !edges.Add((a, b)) || !edges.Add((b, c)) || !edges.Add((c, a)))
                throw new InvalidDataException("Invalid winding or overlapping faces");
        }
    }

    public static Mesh Generate(SKBitmap image, Layer layer)
    {
        int step = layer.Category switch
        {
            "eye" or "interior" or "lip" => 7,
            "brow" or "nose" or "jewel" => 10,
            "skin" => 20,
            "hair" => 28,
            _ => 44
        };
        int w = image.Width, h = image.Height;
        int nx = (w + step - 1) / step, ny = (h + step - 1) / step;
        var used = new bool[nx, ny];
        var pixels = image.GetPixelSpan();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (pixels[4 * (y * w + x) + 3] > 0) used[x / step, y / step] = true;

        var ids = new Dictionary<(int, int), int>();
        var v = new List<float>();
        var uv = new List<float>();
        var idx = new List<int>();
        int Vertex(int col, int row)
        {
            if (ids.TryGetValue((col, row), out var id)) return id;
            float x = Math.Min(col * step, w), y = Math.Min(row * step, h);
            ids[(col, row)] = id = ids.Count;
            v.Add(x + layer.Position.X - layer.Pivot.X);
            v.Add(y + layer.Position.Y - layer.Pivot.Y);
            uv.Add(x / w); uv.Add(y / h);
            return id;
        }
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                if (!used[i, j]) continue;
                int a = Vertex(i, j), b = Vertex(i + 1, j), c = Vertex(i + 1, j + 1), d = Vertex(i, j + 1);
                idx.AddRange([a, b, c, a, c, d]);
            }
        var mesh = new Mesh(v.ToArray(), uv.ToArray(), idx.ToArray());
        mesh.Check();
        return mesh;
    }

    public static void Build(Manifest m, string dir)
    {
        using var scene = Images.Read(Path.Combine(dir, "compose.png"));
        using var canvas = new SKCanvas(scene);
        using var pen = new SKPaint { Color = new(54, 239, 220, 175), StrokeWidth = .65f, IsAntialias = true };
        using var dot = new SKPaint { Color = SKColors.MediumVioletRed };
        using var outline = new SKPaint { Color = SKColors.Gold };
        int count = 0;
        foreach (var l in m.Layers)
        {
            using var bitmap = Images.Read(Path.Combine(dir, l.Texture));
            var path = Path.Combine(dir, "mesh", l.Name + ".json");
            var stamp = Path.Combine(dir, "cache", l.Name + ".mesh");
            var fingerprint = Convert.ToHexString(SHA256.HashData(bitmap.GetPixelSpan())) +
                System.Text.Json.JsonSerializer.Serialize(l) + "-grid-v1";
            Mesh mesh;
            if (File.Exists(path) && File.Exists(stamp) && File.ReadAllText(stamp) == fingerprint)
            {
                mesh = Images.Load<Mesh>(path);
                mesh.Check();
            }
            else
            {
                mesh = Generate(bitmap, l);
                Images.Json(path, mesh, false);
                Images.Write(stamp, System.Text.Encoding.UTF8.GetBytes(fingerprint));
            }
            count += mesh.indices.Length / 3;
            SKPoint ToCanvas(int id) => new(mesh.verts[id * 2] + l.Pivot.X, mesh.verts[id * 2 + 1] + l.Pivot.Y);
            for (int i = 0; i < mesh.indices.Length; i++)
                canvas.DrawLine(ToCanvas(mesh.indices[i]), ToCanvas(mesh.indices[i % 3 == 2 ? i - 2 : i + 1]), pen);
            for (int i = 0; i < mesh.verts.Length / 2; i++) canvas.DrawCircle(ToCanvas(i), 1.1f, dot);
            var px = bitmap.Pixels;
            for (int k = 0; k < px.Length; k++)
            {
                int x = k % bitmap.Width, y = k / bitmap.Width;
                if (px[k].Alpha >= 128 && (x == 0 || y == 0 || x == bitmap.Width - 1 || y == bitmap.Height - 1 ||
                    px[k - 1].Alpha < 128 || px[k + 1].Alpha < 128 || px[k - bitmap.Width].Alpha < 128 || px[k + bitmap.Width].Alpha < 128))
                    canvas.DrawPoint(x + l.Position.X, y + l.Position.Y, outline);
            }
        }
        Images.Save(scene, Path.Combine(dir, "mesh.png"));
        Console.WriteLine($"{count} triangles");
    }
}
