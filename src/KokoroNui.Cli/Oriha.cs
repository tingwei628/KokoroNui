using SkiaSharp;

namespace KokoroNui;

// Coordinates are in the source portrait, sides named from the viewer.
public static partial class Oriha
{
    public const int W = 1024, H = 1536;
    public static readonly Point HeadPivot = new(516, 703), BodyPivot = new(516, 1460);
    public static readonly Point FaceCenter = new(515, 505);
    public static readonly Point LeftIris = new(411, 519), RightIris = new(618, 519);
    public static readonly Point MouthCenter = new(516, 671.5f);
    static readonly string[] Names = ["BackHair","Torso","Neck","EarLeft","EarRight","Face",
        "FrontHair","CrownCurl","LockLeft","LockRight","DropLeft","DropRight","Cravat","Brooch",
        "BrowLeft","BrowRight","ScleraLeft","ScleraRight","IrisLeft","IrisRight","LowerLeft","LowerRight",
        "LashLeft","LashRight","Nose","Cavity","Teeth","Tongue","LipBottom","LipTop"];

    static string Category(int i) => i switch
    {
        0 or 6 or 7 or 8 or 9 => "hair",
        1 or 2 or 12 or 13 => "body",
        3 or 4 or 5 => "skin",
        10 or 11 => "jewel",
        14 or 15 => "brow",
        >= 16 and <= 23 => "eye",
        24 => "nose",
        25 or 26 or 27 => "interior",
        _ => "lip"
    };

    static int[] Labels(SKColor[] src)
    {
        using var map = Images.Blank();
        using var c = new SKCanvas(map);
        void Region(int index, string path)
        {
            using var shape = SKPath.ParseSvgPathData(path);
            using var paint = new SKPaint { Color = new SKColor((byte)index, 0, 0) };
            c.DrawPath(shape, paint);
        }
        Region(1, "M0 850 L307 913 L380 780 L404 790 L627 790 L650 813 L720 911 L1024 842 V1536 H0 Z");
        Region(2, "M410 695 H618 L607 743 L605 816 Q518 846 426 815 L423 735 Z");
        Region(3, "M306 533 Q271 511 260 554 Q252 602 313 644 L340 658 L361 643 L332 570 Z");
        Region(4, "M723 533 Q756 511 766 554 Q774 602 713 644 L687 658 L668 643 L694 570 Z");
        Region(5, "M329 460 L364 378 Q445 293 659 374 L709 481 L706 549 C708 595 679 669 641 697 C613 727 539 777 516 779 C497 779 424 732 392 704 Q350 670 326 589 Z");
        Region(6, "M22 400 V0 H986 V431 L847 547 L705 535 L681 445 L659 378 L629 356 L560 339 L487 337 L400 355 L364 380 L331 456 L321 527 L258 520 Z");
        Region(7, "M394 0 H599 L590 99 Q585 96 574 99 L550 137 L527 95 L449 95 L391 86 Z");
        Region(8, "M299 567 L328 588 C323 633 303 742 302 816 Q308 879 347 891 L303 874 Q325 982 376 976 L333 977 L383 1008 L233 989 L228 787 L271 681 Z");
        Region(9, "M728 567 L701 588 C706 633 726 742 727 816 Q721 879 682 891 L726 874 Q704 982 653 976 L696 977 L646 1008 L796 989 L801 787 L758 681 Z");
        Region(10, "M324 639 L341 635 L347 653 L340 673 Q362 707 337 711 Q308 708 330 672 Z");
        Region(11, "M684 637 L702 636 L702 655 L698 672 Q720 708 693 711 Q668 708 688 672 Z");
        Region(12, "M444 901 L516 917 L585 901 L546 936 Q637 1014 686 1113 L646 1160 L651 1199 L600 1236 L606 1264 L581 1282 L568 1320 L516 1354 L452 1317 L454 1280 L428 1260 L433 1223 L382 1199 L390 1160 L347 1113 Q407 1006 488 936 Z");
        Region(13, "M516 904 Q562 919 543 973 L516 1003 L487 977 Q466 921 516 904 Z");
        Region(24, "M497 571 H529 V625 H497 Z");
        Region(28, "M461 655 H573 V695 H461 Z");
        var labels = map.Pixels.Select(p => (int)p.Red).ToArray();
        for (int k = 0; k < src.Length; k++)
        {
            int x = k % W, y = k / W;
            var p = src[k];
            bool teal = p.Blue > p.Red + 4 && p.Green > p.Red && p.Red < 180;
            if (y is >= 280 and <= 605 && x is > 310 and < 715 && labels[k] is 0 or 5 or 6)
            {
                if (teal && labels[k] == 5) labels[k] = 6;
                if (!teal && p.Red > 145 && p.Red > p.Blue + 20 && x > 321 && x < 706 && (x < 683 || y > 407) && labels[k] != 5) labels[k] = 5;
            }
            if (labels[k] is 8 or 9 && p.Red > 150 && y < 651) labels[k] = x < 512 ? 3 : 4;
            if (labels[k] is 8 or 9 && y > 855 && (!teal || p.Green + 12 < p.Blue && p.Green < 61))
                labels[k] = 1;
            if (labels[k] is 10 or 11 && (teal || p.Red > 210 && p.Blue > 120 && y < 653)) labels[k] = y > 651 ? 0 : (x < 512 ? 3 : 4);
            if (y > 744 && y < 782 && x >= 430 && x < 603 && !teal)
                labels[k] = y < 779 - .42f * Math.Abs(x - 516) ? 5 : 2;
            if (y > 646 && y < 745 && x > 350 && x < 682 && p.Red > 165 && labels[k] == 0) labels[k] = 5;
            if (y > 855 && y < 932 && labels[k] == 1 && p.Green > p.Red + 12 && p.Green > p.Blue - 14 && (x is > 231 and < 339 or > 690 and < 798))
                labels[k] = x < 512 ? 8 : 9;
            if (labels[k] == 28 && y <= LipLine(x) + 1) labels[k] = 29;
            if (y < 398 || y > 566) continue;
            int side = x < 512 ? 0 : 1;
            float u = side == 0 ? x : 1029 - x;
            if (y < 458 && u >= 338 && u < 480 && y > 404 && y < 446 && (p.Red < 167 || p.Green < 108) && !teal)
                labels[k] = 14 + side;
            if (u < 304 || u > 472 || y < 460) continue;
            float top = Upper(u), bottom = Lower(u);
            float radius = MathF.Pow((u - LeftIris.X) / 36.7f, 2) + MathF.Pow((y - LeftIris.Y) / 36.5f, 2);
            if (u >= 346 && u <= 467 && y >= top && y < bottom)
                labels[k] = (radius <= 1.01f ? 18 : 16) + side;
            else if (y < top && y >= 459 && (u >= 348 || y >= 478 && y <= 519 && !teal && p.Green < 115))
                labels[k] = 22 + side;
            else if (u >= 335 && y >= bottom && y < 564 && y > 521 && p.Green < 161 && !teal) labels[k] = 20 + side;
        }
        return labels;
    }

    public static float LipLine(float x) => MouthCenter.Y - 6.5f * MathF.Pow((x - MouthCenter.X) / 50, 2);
    public static float Upper(float x) => Curve(x, [346, 354, 365, 380, 398, 415, 430, 445, 457, 467], [514, 509, 503, 497, 494, 494, 497, 504, 514, 526]);
    public static float Lower(float x) => Curve(x, [346, 354, 365, 380, 398, 415, 430, 445, 457, 467], [514, 531, 542, 549, 553, 552, 551, 549, 543, 526]);
    static float Curve(float x, ReadOnlySpan<float> xs, ReadOnlySpan<float> ys)
    {
        for (int i = 1; i < xs.Length; i++) if (x < xs[i])
            return float.Lerp(ys[i - 1], ys[i], Math.Clamp((x - xs[i - 1]) / (xs[i] - xs[i - 1]), 0, 1));
        return ys[^1];
    }
}
