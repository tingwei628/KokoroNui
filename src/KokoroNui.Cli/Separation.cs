using SkiaSharp;

namespace KokoroNui;

public static partial class Oriha
{
    public static void Import(string original,string dir, bool fill)
    {
        using var image=Images.Read(original);
        if (image.Width!=W || image.Height!=H) throw new InvalidDataException("Expected Oriha 1024x1536");
        var src=image.Pixels;
        var labels=Labels(src);
        var result=new Manifest(W,H,[]);
        for (int i=0;i<Names.Length;i++)
        {
            if (!fill && Category(i)=="interior") continue;
            var pixels=new SKColor[W*H];
            for(int k=0;k<src.Length;k++)
            {
                if(labels[k]!=i) continue;
                var p=src[k];
                if(fill && p.Alpha<20) continue;
                if(fill && i is 22 or 23 && p.Green>125 && p.Red>182 && p.Blue<221)
                {
                    // Remove skin matte around eyelid folds.
                    p=p.WithAlpha((byte)Math.Clamp((211-p.Green)*3,0,255));
                }
                pixels[k]=fill && p.Alpha>=235?p.WithAlpha(255):p;
            }
            using var cut=Images.Blank();
            cut.Pixels=pixels;
            using var finished=Images.Blank();
            using (var canvas=new SKCanvas(finished))
            {
                
                if(fill) { canvas.Save(); Underpaint(i,canvas); canvas.Restore(); }
                canvas.DrawBitmap(cut,0,0);
            }
            var data=finished.GetPixelSpan();
            int left=W,right=0,top=H,bottom=0;
            for(int k=0;k<src.Length;k++)
            {
                if(data[k*4+3]==0) continue;
                int x=k%W,y=k/W;
                left=Math.Min(left,x); right=Math.Max(right,x);
                top=Math.Min(top,y); bottom=Math.Max(bottom,y);
            }
            if(left>right) throw new InvalidDataException(Names[i]);
            var rect=new SKRectI(Math.Max(0,left-2),Math.Max(0,top-2),Math.Min(W,right+3),Math.Min(H,bottom+3));
            using var crop=Images.Blank(rect.Width,rect.Height);
            using (var canvas=new SKCanvas(crop)) canvas.DrawBitmap(finished,-rect.Left,-rect.Top);
            string file=(fill?"filled/":"raw/")+Names[i]+".png";
            Images.Save(crop,Path.Combine(dir,file));
            var pivot=i switch
            {
                7=>new Point(552,120), 8=>new(312,592),9=>new(716,592),10=>new(335,645),11=>new(694,645),
                12 or 13=>new(516,948), 1=>new(516,1460), 2=>new(516,815),
                _=>new((left+right)/2f,(top+bottom)/2f)
            };
            int? mask=fill?i switch {18=>26,19=>27,26 or 27=>35,_=>(int?)null}:null;
            int order=i switch {12=>15,13=>16,8=>17,9=>18,10=>19,11=>20,_=>i*3};
            if (i==5) order=12+2;
            if (i==6) order=21;
            if (i==7) order=22;
            result.Layers.Add(new(i+10,Names[i],file,new(rect.Left,rect.Top),pivot,
                new(rect.Left,rect.Top,rect.Width,rect.Height), Category(i)=="body"?2:3, order,Category(i),mask));
        }
        result.Check(dir);
        Images.Json(Path.Combine(dir,fill?"manifest.json":"raw.json"),result);
        Images.Compose(result,dir,Path.Combine(dir,fill?"compose.png":"raw.png"));
        Console.WriteLine($"{result.Layers.Count} layers at {dir}");
    }
}
