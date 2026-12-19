using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.StaticFiles;

namespace KokoroNui;

public static class Viewer
{
    public static WebApplication Create(byte[] model, int port = 5093)
    {
        string root = Environment.GetEnvironmentVariable("PAPERDOLL_VIEWER")
            ?? Path.GetFullPath("../PaperDoll.WebGL/artifacts/webgl", FindRepo());
        var builder = WebApplication.CreateBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        var app = builder.Build();
        var types = new FileExtensionContentTypeProvider();
        types.Mappings[".mjs"] = "text/javascript";
        types.Mappings[".wasm"] = "application/wasm";
        app.MapGet("/", () => Results.Content(File.ReadAllText(Path.Combine(root,"index.html"))
            .Replace("Load sample · Mochi", "Reload KokoroNui"), "text/html"));
        app.MapGet("/mochi.inp", () => Results.Bytes(model, "application/octet-stream"));
        app.UseRouting();
        app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(root), ContentTypeProvider = types });
        return app;
    }

    public static string FindRepo()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "KokoroNui.slnx"))) return dir.FullName;
        throw new DirectoryNotFoundException("Set PAPERDOLL_VIEWER to the published WebGL directory.");
    }
}
