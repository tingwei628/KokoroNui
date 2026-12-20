using System.Security.Cryptography;
using System.Text.Json;

namespace KokoroNui;

public static class Pipeline
{
    public static void Build(string original, string dir)
    {
        Oriha.Import(original, dir, false);
        Oriha.Import(original, dir, true);
        Run("mesh", dir);
        Run("animate", dir);
        Run("export", dir);
    }

    public static void Run(string stage, string dir)
    {
        var m = Images.Load<Manifest>(Path.Combine(dir, "manifest.json"));
        m.Check(dir);
        string rig = Path.Combine(dir, "rig.json");
        if (stage is "compose" or "update")
        {
            Images.Compose(m, dir, Path.Combine(dir, "compose.png"));
            if (stage == "compose") return;
        }
        if (stage is "mesh" or "update")
        {
            Mesh.Build(m, dir);
            if (stage == "mesh") return;
        }
        if (stage is "rig" or "animate" or "update")
        {
            var model = new Rig(m, dir).Model(stage != "rig");
            Images.Json(rig, model, false);
            if (stage != "update") return;
        }
        var json = Images.Load<JsonElement>(rig);
        var textures = m.Layers.Select(l => Texture(dir, l)).ToArray();
        var bytes = Inp.Encode(json, textures, out var puppet);
        foreach (var l in m.Layers)
        {
            if (!puppet.TryGetNode((uint)l.Id, out var node) || node is not PaperDoll.Part part ||
                part.Name != l.Name || part.TextureSlots[0] != m.Layers.IndexOf(l) ||
                part.Parent?.Uuid != l.ParentId || part.ZSort != -l.DrawOrder ||
                part.Masks.Count != (l.Mask.HasValue ? 1 : 0) || (l.Mask.HasValue && part.Masks[0].SourceUuid != l.Mask))
                throw new InvalidDataException($"Rig diverges from {l.Name}. Run update.");
        }
        Images.Write(Path.Combine(dir, "Oriha.inp"), bytes);
        Console.WriteLine($"{bytes.Length} bytes");
    }

    // Only the premultiplied pixels are cached. Art PNGs remain in straight alpha.
    static byte[] Texture(string dir, Layer layer)
    {
        string path = Path.Combine(dir, layer.Texture);
        string key = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        string cache = Path.Combine(dir, "cache", "rgba-v1", key + ".png");
        if (File.Exists(cache)) return File.ReadAllBytes(cache);
        using var bitmap = Images.Read(path);
        var bytes = Inp.Texture(bitmap);
        Images.Write(cache, bytes);
        return bytes;
    }
}
