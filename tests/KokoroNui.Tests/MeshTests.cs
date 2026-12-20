using SkiaSharp;
namespace KokoroNui.Tests;

public class MeshTests
{
    [Fact]
    public void CoversSparseAlphaIncludingLastPartialCell()
    {
        using var b = Images.Blank(23, 15);
        b.SetPixel(0, 0, SKColors.Black);
        b.SetPixel(22, 14, SKColors.Red);
        Layer layer = new(10, "test", "test.png", new(15, 30), new(15, 30), new(15, 30, 23, 15), 3, 4, "eye", null);
        var mesh = Mesh.Generate(b, layer);
        Assert.Equal(12, mesh.indices.Length);
        Assert.Contains(0f, mesh.uvs);
        Assert.Contains(1f, mesh.uvs);
        Assert.Equal(23, mesh.verts.Max());
        Assert.Throws<InvalidDataException>(() => (mesh with { indices = [0, 0, 2] }).Check());
        Assert.Throws<InvalidDataException>(() => (mesh with { indices = [0, 1, 100] }).Check());
        Assert.Throws<InvalidDataException>(() => (mesh with { indices = [0, 2, 1] }).Check());
    }
}
