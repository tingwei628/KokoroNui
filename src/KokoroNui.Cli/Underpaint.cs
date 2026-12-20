using SkiaSharp;

namespace KokoroNui;

public static partial class Oriha
{
    // Painted underlaps stay behind source pixels. The mouth interior is new artwork.
    static void Underpaint(int i, SKCanvas c)
    {
        void Fill(string path, string a, string? b = null, float stroke = 0)
        {
            using var shape = SKPath.ParseSvgPathData(path);
            using var p = new SKPaint { IsAntialias = true, Color = SKColor.Parse(a) };
            using var shader = b == null ? null : SKShader.CreateLinearGradient(
                new(0, shape.Bounds.Top), new(0, shape.Bounds.Bottom), [SKColor.Parse(a), SKColor.Parse(b)], null, SKShaderTileMode.Clamp);
            p.Shader = shader;
            c.DrawPath(shape, p);
            if (stroke > 0)
            {
                p.Shader = null; p.Color = SKColor.Parse("#6d2431"); p.StrokeWidth = stroke; p.Style = SKPaintStyle.Stroke;
                c.DrawPath(shape, p);
            }
        }
        switch (i)
        {
            case 0:
                Fill("M190 373 Q506 29 833 397 L789 652 L748 731 L602 762 L428 762 L285 731 Z", "#193545", "#132b3b");
                Fill("M174 421 Q303 248 512 202 Q725 224 842 436 L844 468 L807 557 L702 592 L685 506 L341 505 L317 594 Z", "#163040", "#0f2330");
                Fill("M438 134 Q509 105 570 117 L530 240 L471 231 Z", "#1a3342");
                break;
            case 1:
                Fill("M401 852 L373 869 L294 923 L231 939 L212 1032 L399 1023 Z M628 852 L656 869 L735 923 L798 939 L817 1032 L630 1023 Z", "#20213a", "#30304b");
                Fill("M441 898 L592 898 L701 1121 L645 1240 L591 1339 L513 1373 L436 1339 L338 1115 Z", "#c79880", "#f7d6bb");
                Fill("M410 811 L621 811 L615 858 H410 Z", "#f9d9bb");
                break;
            case 2: Fill("M427 642 L603 642 L603 816 Q514 843 429 816 Z", "#af6255", "#f6bfa4"); break;
            case 3: Fill("M278 549 L332 560 L363 640 L329 652 Z", "#e8a28c", "#ffceae"); break;
            case 4: Fill("M751 549 L697 560 L666 640 L700 652 Z", "#e8a28c", "#ffceae"); break;
            case 5:
                Fill("M329 473 Q330 238 514 238 Q698 238 711 473 L702 555 Q694 626 653 675 L522 756 L396 684 Q328 608 328 555 Z", "#ffc6a6", "#ffe2cf");
                Fill("M326 400 H703 V562 H326 Z", "#ffdfcb", "#ffdfcf");
                Fill("M450 565 H577 V697 H450 Z", "#ffe2d1", "#ffe2ce");
                break;
            case 12: Fill("M484 933 Q513 896 550 939 L528 999 H495 Z", "#660f20"); break;
            case 16:
            case 17:
                if (i == 17) { c.Translate(1029, 0); c.Scale(-1, 1); }
                Fill("M346 514 C377 488 437 481 467 526 Q453 562 383 550 Q356 546 346 514 Z", "#ddaead", "#fffafa");
                break;
            case 18:
            case 19:
                if (i == 19) { c.Translate(1029, 0); c.Scale(-1, 1); }
                Fill("M375 519 C375 470 447 470 447 519 C447 568 375 568 375 519 Z", "#2d0e17", "#dc7517", 1.6f);
                break;
            case 25: Fill("M468 665 Q515 646 564 665 Q547 739 490 700 Q478 692 468 665 Z", "#471423", "#c44a52", 3); break;
            case 26: Fill("M472 664 Q518 642 560 664 Q523 674 472 664 Z", "#e7babc", "#fff9f6"); break;
            case 27: Fill("M477 701 Q511 670 551 696 L542 718 H488 Z", "#fa8e8d", "#eb626b"); break;
        }
    }
}
