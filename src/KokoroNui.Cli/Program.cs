using KokoroNui;
return Command.Run(args);

namespace KokoroNui
{
    public static class Command
    {
        const string Usage = """
            KokoroNui 0.1   |   Oriha portrait
            build ORIGINAL.png DIR      regenerate everything from the source
            import ORIGINAL.png DIR     extract the visible parts
            inpaint ORIGINAL.png DIR    extract and fill for animation
            compose DIR                 flatten the filled rest pose
            mesh DIR                    mesh each layer and draw the overlay
            rig DIR                     write the parameter rig without clips
            animate DIR                 write the complete animated rig
            export DIR                  pack rig.json and textures into Oriha.inp
            update DIR                  rebuild from edited filled layers
            probe FILE.inp              write the non-character test model
            validate FILE.inp           check KokoroNui output with PaperDoll.Core
            serve FILE.inp              host the local viewer on port 5093
            """;

        public static int Run(string[] args)
        {
            try
            {
                switch (args)
                {
                    case ["build", var original, var output]:
                        Pipeline.Build(original, output);
                        break;
                    case ["import" or "inpaint", var original, var dir]:
                        Oriha.Import(original, dir, args[0] == "inpaint");
                        break;
                    case ["rig" or "animate" or "export" or "mesh" or "compose" or "update", var dir]:
                        Pipeline.Run(args[0], dir);
                        break;
                    case ["version"]: Console.WriteLine("KokoroNui 0.1"); break;
                    case ["probe", var file]: Images.Write(file, Inp.Probe()); break;
                    case ["validate", var file]:
                        var puppet = Inp.Validate(File.ReadAllBytes(file));
                        Console.WriteLine($"{puppet.Meta.Name} / {puppet.Nodes.Count} nodes / {puppet.Parameters.Count} parameters");
                        break;
                    case ["serve", var path]:
                        Console.WriteLine("PaperDoll.WebGL at http://127.0.0.1:5093/");
                        using (var app = Viewer.Create(File.ReadAllBytes(path))) app.Run();
                        break;
                    case [] or ["--help"]: Console.WriteLine(Usage); break;
                    default: Console.Error.WriteLine(Usage); return 2;
                }
                return 0;
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException
                or PaperDoll.PuppetFormatException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }
    }
}
