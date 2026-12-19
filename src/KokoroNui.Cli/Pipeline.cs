using System.Text.Json;
namespace KokoroNui;

public static class Pipeline
{
    public static void Run(string stage,string dir)
    {
        string file=Path.Combine(dir,"manifest.json");
        var m=Images.Load<Manifest>(file);
        m.Check(dir);
        string rig=Path.Combine(dir,"rig.json");
        if(stage is "rig" or "animate")
        {
            var model=new Rig(m,dir).Model(stage=="animate");
            Images.Json(rig,model,false);
            return;
        }
        var json=Images.Load<JsonElement>(rig);
        var textures=m.Layers.Select(l=>{
            using var bitmap=Images.Read(Path.Combine(dir,l.Texture));
            return Inp.Texture(bitmap);
        }).ToArray();
        var bytes=Inp.Encode(json,textures);
        Images.Write(Path.Combine(dir,"Oriha.inp"),bytes);
        Console.WriteLine($"{bytes.Length} bytes");
    }
}
