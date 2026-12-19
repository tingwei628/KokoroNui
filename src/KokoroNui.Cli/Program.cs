using KokoroNui;
return Command.Run(args);

namespace KokoroNui
{
    public static class Command
    {
        public static int Run(string[] args)
        {
            switch (args)
            {
                case ["import" or "inpaint", var original, var dir]: Oriha.Import(original,dir,args[0]=="inpaint"); break;
                case ["rig" or "animate" or "export", var directory]: Pipeline.Run(args[0],directory); break;
                case ["mesh", var root]: Mesh.Build(Images.Load<Manifest>(Path.Combine(root,"manifest.json")),root); break;
                case ["compose", var folder]: Images.Compose(Images.Load<Manifest>(Path.Combine(folder,"manifest.json")),folder,Path.Combine(folder,"compose.png")); break;
                case ["version"]: Console.WriteLine("KokoroNui 0.1"); break;
                case ["probe", var output]: File.WriteAllBytes(output, Inp.Probe()); break;
                case ["validate", var input]:
                    var puppet = Inp.Validate(File.ReadAllBytes(input));
                    Console.WriteLine($"{puppet.Meta.Name} / {puppet.Nodes.Count} nodes / {puppet.Parameters.Count} parameters");
                    break;
                case ["serve", var path]:
                    using (var app = Viewer.Create(File.ReadAllBytes(path))) app.Run();
                    break;
                default: Console.Error.WriteLine("version | probe FILE | validate FILE | serve FILE"); return 2;
            }
            return 0;
        }
    }
}
