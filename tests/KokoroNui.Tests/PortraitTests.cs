using PaperDoll;
using System.Numerics;
using SkiaSharp;

namespace KokoroNui.Tests;

public sealed class PortraitFactAttribute : FactAttribute
{
    public PortraitFactAttribute()
    {
        if (!File.Exists(Path.Combine(Viewer.FindRepo(), "assets", "characters", "oriha", "original.png")))
            Skip = "Requires private Oriha art and a local build.";
    }
}

[Trait("Category", "Portrait")]
public class PortraitTests
{
    static readonly string Dir = Path.Combine(Viewer.FindRepo(), "artifacts", "oriha");
    static Puppet Load() => Inp.Validate(File.ReadAllBytes(Path.Combine(Dir, "Oriha.inp")));

    [PortraitFact]
    public void CleanRebuildMatchesSavedModel()
    {
        string source = Path.Combine(Viewer.FindRepo(), "assets", "characters", "oriha", "original.png");
        string scratch = Directory.CreateTempSubdirectory("KokoroNui-").FullName;
        try
        {
            Pipeline.Build(source, scratch);
            var expected = File.ReadAllBytes(Path.Combine(Dir, "Oriha.inp"));
            var generated = Path.Combine(scratch, "Oriha.inp");
            Assert.True(expected.AsSpan().SequenceEqual(File.ReadAllBytes(generated)));
            var unchanged = Path.Combine(scratch, "mesh", "Face.json");
            var before = File.GetLastWriteTimeUtc(unchanged);
            Pipeline.Run("update", scratch);
            Assert.Equal(before, File.GetLastWriteTimeUtc(unchanged));
            Assert.True(expected.AsSpan().SequenceEqual(File.ReadAllBytes(generated)));
            var iris = Path.Combine(scratch, "filled", "IrisLeft.png");
            using var edit = Images.Read(iris);
            edit.SetPixel(edit.Width / 2, edit.Height / 2, SKColors.DarkRed);
            Images.Save(edit, iris);
            Pipeline.Run("update", scratch);
            Assert.Equal(before, File.GetLastWriteTimeUtc(unchanged));
            Assert.False(expected.AsSpan().SequenceEqual(File.ReadAllBytes(generated)));
        }
        finally
        {
            Directory.Delete(scratch, true);
        }
    }

    [PortraitFact]
    public void RegisteredLayersPreserveOriginal()
    {
        using var art = Images.Read(Path.Combine(Viewer.FindRepo(), "assets", "characters", "oriha", "original.png"));
        foreach (bool raw in new[] { true, false })
        {
            var m = Images.Load<Manifest>(Path.Combine(Dir, raw ? "raw.json" : "manifest.json"));
            m.Check(Dir);
            Assert.Equal(raw ? 27 : 30, m.Layers.Count);
            using var composite = Images.Read(Path.Combine(Dir, raw ? "raw.png" : "compose.png"));
            var a = art.GetPixelSpan();
            var b = composite.GetPixelSpan();
            long error = 0;
            for (int i = 0; i < a.Length; i++) error += Math.Abs(a[i] - b[i]);
            Assert.True(error / (double)a.Length < (raw ? .5 : 5), $"Average channel difference {error / (double)a.Length}");
            var bad = m with { Layers = [.. m.Layers, m.Layers[0]] };
            Assert.Throws<InvalidDataException>(() => bad.Check(Dir));
        }
    }

    [PortraitFact]
    public void AllInkCoveredAndMappedToSourcePixels()
    {
        var m = Images.Load<Manifest>(Path.Combine(Dir, "manifest.json"));
        foreach (var l in m.Layers)
        {
            using var tex = Images.Read(Path.Combine(Dir, l.Texture));
            var mesh = Images.Load<Mesh>(Path.Combine(Dir, "mesh", l.Name + ".json"));
            mesh.Check();
            using var coverage = Images.Blank(tex.Width, tex.Height);
            using var canvas = new SKCanvas(coverage);
            using var pen = new SKPaint { Color = SKColors.White };
            SKPoint Pixel(int id) => new(mesh.verts[id * 2] + l.Pivot.X - l.Position.X, mesh.verts[id * 2 + 1] + l.Pivot.Y - l.Position.Y);
            for (int i = 0; i < mesh.verts.Length / 2; i++)
            {
                var pos = Pixel(i);
                Assert.Equal(pos.X, mesh.uvs[i * 2] * tex.Width, 3);
                Assert.Equal(pos.Y, mesh.uvs[i * 2 + 1] * tex.Height, 3);
            }
            using var path = new SKPath();
            for (int i = 0; i < mesh.indices.Length; i += 3)
            {
                path.MoveTo(Pixel(mesh.indices[i]));
                path.LineTo(Pixel(mesh.indices[i + 1]));
                path.LineTo(Pixel(mesh.indices[i + 2]));
                path.Close();
            }
            canvas.DrawPath(path, pen);
            var alpha = tex.GetPixelSpan();
            var cover = coverage.GetPixelSpan();
            for (int k = 3; k < alpha.Length; k += 4)
                if (alpha[k] > 0 && cover[k] == 0) Assert.Fail($"Missing triangle on {l.Name} at pixel {k / 4}");
        }
    }

    [PortraitFact]
    public void MasksBlinkAndContinuousProjection()
    {
        var model = Load();
        Assert.Equal(34, model.Nodes.Count);
        Assert.Equal(30, model.Textures.Count);
        Assert.Equal(15, model.Parameters.Count);
        var instance = model.CreateInstance();
        instance.PhysicsEnabled = false;
        instance.Update(0);
        DrawItem Item(string name) => instance.DrawList.Single(d => d.Node.Name == name);
        Assert.Equal("ScleraLeft", Assert.Single(Item("IrisLeft").Masks).Source.Node.Name);
        Assert.Equal("Cavity", Assert.Single(Item("Teeth").Masks).Source.Node.Name);
        Assert.Equal("BackHair", instance.DrawList[0].Node.Name);
        var nose = Item("Nose").Positions[0];
        var face = Item("Face").Positions.ToArray();
        instance.SetParameterValue(model.FindParameter("HeadAngleX")!, new(.5f, 0));
        instance.Update(0);
        var half = Item("Nose").Positions[0];
        instance.SetParameterValue(model.FindParameter("HeadAngleX")!, Vector2.UnitX);
        instance.Update(0);
        var full = Item("Nose").Positions[0];
        Assert.InRange(full.X - nose.X, 30, 48);
        Assert.InRange(Vector2.Distance(Vector2.Lerp(nose, full, .5f), half), 0, .01f);
        var deltas = Item("Face").Positions.ToArray().Select((v, i) => v.X - face[i].X).ToArray();
        Assert.True(deltas.Max() - deltas.Min() > 15);
        instance.SetParameterValue(model.FindParameter("EyeOpenLeft")!, Vector2.Zero);
        instance.Update(0);
        Assert.DoesNotContain(instance.DrawList, d => (d.Node.Name is "IrisLeft" or "ScleraLeft") && d.Opacity > 0);
        Assert.True(Item("IrisRight").Opacity > .99f);
        CheckTriangles(instance);
    }

    static void CheckTriangles(PuppetInstance instance)
    {
        foreach (var draw in instance.DrawList)
        {
            var p = draw.Positions;
            var idx = draw.Indices;
            for (int i = 0; i < idx.Length; i += 3)
            {
                var a = p[idx[i]];
                var b = p[idx[i + 1]] - a;
                var c = p[idx[i + 2]] - a;
                float area = b.X * c.Y - b.Y * c.X;
                if (!float.IsFinite(area) || area <= 0 || MathF.Abs(a.X) > 2200 || MathF.Abs(a.Y) > 2200)
                    Assert.Fail($"{draw.Node.Name} invalid triangle {i / 3} area {area} at {instance.Time}");
            }
        }
    }

    [PortraitFact]
    public void CombinedExtremesKeepWinding()
    {
        var model = Load();
        var instance = model.CreateInstance();
        instance.PhysicsEnabled = false;
        for (int i = 0; i < 64; i++)
        {
            foreach (var p in model.Parameters)
                instance.SetParameterValue(p, (i & (1 << (p.Index % 6))) == 0 ? p.Min : p.Max);
            instance.Update(1f / 60);
            CheckTriangles(instance);
        }
    }

    [PortraitFact]
    public void FixedTimeAnimationAndPendulum()
    {
        var model = Load();
        var instance = model.CreateInstance();
        var sway = model.FindParameter("Sway")!;
        var blink = model.FindParameter("EyeOpenLeft")!;
        var breath = model.FindParameter("Breath")!;
        Assert.NotNull(sway.PhysicsDriver);
        Assert.Equal(5, model.Animations.Count);
        instance.PlayAnimation("Idle", true);
        float peak = 0, minEye = 1, peakBreath = 0;
        for (int i = 0; i < 1200; i++)
        {
            instance.Update(1f / 60);
            peak = Math.Max(peak, Math.Abs(instance.GetEvaluatedValue(sway).X));
            minEye = Math.Min(minEye, instance.GetEvaluatedValue(blink).X);
            peakBreath = Math.Max(peakBreath, instance.GetEvaluatedValue(breath).X);
            if (i % 6 == 0) CheckTriangles(instance);
        }
        Assert.InRange(peak, .01f, .98f);
        Assert.InRange(minEye, 0, .02f);
        Assert.InRange(peakBreath, .95f, 1);
        var frozen = instance.GetEvaluatedValue(sway);
        instance.PhysicsEnabled = false;
        for (int i = 0; i < 60; i++) instance.Update(1f / 60);
        Assert.Equal(frozen, instance.GetEvaluatedValue(sway));
        instance.SetParameterValue(sway, Vector2.Zero);
        instance.Update(1f / 60);
        Assert.Equal(0, instance.GetEvaluatedValue(sway).X, 4);
    }
}
