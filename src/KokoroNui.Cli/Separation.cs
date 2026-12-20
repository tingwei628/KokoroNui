using SkiaSharp;

namespace KokoroNui;

public static partial class Oriha
{
    static void RemoveDust(SKColor[] pixels)
    {
        var visited = new bool[pixels.Length];
        var region = new List<int>();
        for (int k = 0; k < pixels.Length; k++)
        {
            if (visited[k] || pixels[k].Alpha == 0) continue;
            region.Clear();
            visited[k] = true;
            region.Add(k);
            for (int j = 0; j < region.Count; j++)
            {
                int x = region[j] % W, y = region[j] / W;
                for (int row = Math.Max(0, y - 1); row <= Math.Min(H - 1, y + 1); row++)
                    for (int col = Math.Max(0, x - 1); col <= Math.Min(W - 1, x + 1); col++)
                    {
                        int next = row * W + col;
                        if (visited[next] || pixels[next].Alpha == 0) continue;
                        visited[next] = true;
                        region.Add(next);
                    }
            }
            if (region.Count < 60) foreach (int pixel in region) pixels[pixel] = SKColors.Transparent;
        }
    }

    public static void Import(string original, string dir, bool fill)
    {
        using var image = Images.Read(original);
        if (image.Width != W || image.Height != H) throw new InvalidDataException("Expected Oriha 1024x1536");
        var src = image.Pixels;
        var labels = Labels(src);
        var result = new Manifest(W, H, []);
        for (int i = 0; i < Names.Length; i++)
        {
            if (!fill && Category(i) == "interior") continue;
            var pixels = new SKColor[W * H];
            for (int k = 0; k < src.Length; k++)
            {
                if (labels[k] != i)
                {
                    // Carry a short strip of the adjacent hair under the seam so linear filtering
                    // cannot expose the stage. Keep skin and the outside silhouette untouched.
                    if (fill && i == 0 && labels[k] == 6 && k / W is >= 378 and <= 557 && labels[k + W * 15] == 0)
                        pixels[k] = src[k];
                    if (fill && i == 6 && labels[k] == 7 && k / W is >= 85 and <= 135 && labels[k + W * 12] == 6)
                        pixels[k] = src[k];
                    continue;
                }
                var p = src[k];
                if (fill && p.Alpha < 20) continue;
                if (fill)
                {
                    int x = k % W, y = k / W, u = x < 512 ? x : 1029 - x;
                    // Clear residual eyelash pixels and the old brow shadow before warping.
                    if (i == 5 && u is >= 326 and <= 477 && y is >= 401 and <= 562 &&
                        (y >= 452 || p.Green < 193))
                        p = new SKColor(255, (byte)(222 + (y - 401) / 54), (byte)(203 + (y - 401) / 25));
                    if (i == 5 && u is >= 326 and <= 477 && y is > 562 and <= 582)
                    {
                        float t = (582 - y) / 20f;
                        p = new SKColor((byte)float.Lerp(p.Red, 255, t), (byte)float.Lerp(p.Green, 225, t), (byte)float.Lerp(p.Blue, 209, t));
                    }
                    if (i is 16 or 17 && Math.Abs(u - 411) < 41 && y >= Oriha.Upper(u) && y < Oriha.Lower(u))
                        p = new SKColor(255, 248, 244);
                    if (i == 5 && y is >= 405 and <= 455 && u > 338 && u < 476)
                        p = new SKColor(255, 222, 204);
                    if (i == 5 && y > 294 && y < 389 && u >= 357 && p.Green < 168)
                        p = new SKColor(254, 215, 193);
                    if (i == 2 && (x < 425 || x > 604) && y < 750) continue;
                    if (i == 1 && u is > 232 and < 354 && y is > 834 and < 1007 && p.Blue > p.Red && p.Green >= p.Blue - 9)
                        continue;
                    if (i == 0 && y > 790) continue;
                    if (i is 14 or 15 && u < 363 && y < 433 - (u - 338) * .46f) continue;
                    if (i is 8 or 9 && y is >= 875 and < 933 && u > 302 + (y - 875) * .39f) continue;
                    if (i is 8 or 9 && y > 870 && p.Green < p.Blue - 5 && p.Green < p.Red + 13) continue;
                    if (i is 8 or 9 && y > 900 && p.Alpha < 112) continue;
                    if (i is 16 or 17 && u < 379 && y > 513 && p.Red < 110)
                        p = new SKColor(241, 218, 217);
                    if (i == 1 && u is > 231 and < 351 && y < 917 && y < 1097 - u * .58f) continue;
                    if (i is 8 or 9 && y > 900 && p.Green < p.Blue - 9) continue;
                }
                if (fill && i is 22 or 23 && p.Green > 125 && p.Red > 182 && p.Blue < 221)
                {
                    // Remove skin matte around eyelid folds.
                    p = p.WithAlpha((byte)Math.Clamp((211 - p.Green) * 3, 0, 255));
                }
                pixels[k] = fill && p.Alpha >= 235 ? p.WithAlpha(255) : p;
            }
            if (fill && i is 8 or 9 or 14 or 15) RemoveDust(pixels);
            using var cut = Images.Blank();
            cut.Pixels = pixels;
            using var finished = Images.Blank();
            using (var canvas = new SKCanvas(finished))
            {

                if (fill) { canvas.Save(); Underpaint(i, canvas); canvas.Restore(); }
                canvas.DrawBitmap(cut, 0, 0);
            }
            var data = finished.GetPixelSpan();
            int left = W, right = 0, top = H, bottom = 0;
            for (int k = 0; k < src.Length; k++)
            {
                if (data[k * 4 + 3] == 0) continue;
                int x = k % W, y = k / W;
                left = Math.Min(left, x); right = Math.Max(right, x);
                top = Math.Min(top, y); bottom = Math.Max(bottom, y);
            }
            if (left > right) throw new InvalidDataException(Names[i]);
            var rect = new SKRectI(Math.Max(0, left - 2), Math.Max(0, top - 2), Math.Min(W, right + 3), Math.Min(H, bottom + 3));
            using var crop = Images.Blank(rect.Width, rect.Height);
            using (var canvas = new SKCanvas(crop)) canvas.DrawBitmap(finished, -rect.Left, -rect.Top);
            string file = (fill ? "filled/" : "raw/") + Names[i] + ".png";
            Images.Save(crop, Path.Combine(dir, file));
            var pivot = i switch
            {
                7 => new Point(552, 120),
                8 => new(312, 592),
                9 => new(716, 592),
                10 => new(335, 645),
                11 => new(694, 645),
                12 or 13 => new(516, 948),
                1 => new(516, 1460),
                2 => new(516, 815),
                _ => new((left + right) / 2f, (top + bottom) / 2f)
            };
            int? mask = fill ? i switch { 18 => 26, 19 => 27, 26 or 27 => 35, _ => (int?)null } : null;
            int order = i switch { 12 => 15, 13 => 16, 8 => 17, 9 => 18, 10 => 19, 11 => 20, _ => i * 3 };
            if (i == 5) order = 12 + 2;
            if (i == 6) order = 21;
            if (i == 7) order = 22;
            result.Layers.Add(new(i + 10, Names[i], file, new(rect.Left, rect.Top), pivot,
                new(rect.Left, rect.Top, rect.Width, rect.Height), Category(i) == "body" ? 2 : 3, order, Category(i), mask));
        }
        result.Check(dir);
        if (fill)
        {
            var contour = new[] { 346, 354, 365, 380, 398, 415, 430, 445, 457, 467 };
            Images.Json(Path.Combine(dir, "landmarks.json"), new
            {
                HeadPivot,
                BodyPivot,
                FaceCenter,
                LeftIris,
                RightIris,
                MouthCenter,
                LeftLid = contour.Select(x => new { X = x, Top = Upper(x), Bottom = Lower(x) }),
                RightLid = contour.Select(x => new { X = 1029 - x, Top = Upper(x), Bottom = Lower(x) })
            });
        }
        Images.Json(Path.Combine(dir, fill ? "manifest.json" : "raw.json"), result);
        Images.Compose(result, dir, Path.Combine(dir, fill ? "compose.png" : "raw.png"));
        Console.WriteLine($"{result.Layers.Count} layers at {dir}");
    }
}
