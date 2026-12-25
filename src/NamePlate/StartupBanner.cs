using System.Text;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using Spectre.Console;

namespace NamePlate;

/// <summary>
/// One line when the SPT server finishes loading: "Name Plate" in a rainbow and its version.
///
/// It goes straight to Spectre.Console's AnsiConsole, the console SPT's own console logger writes
/// to. Not through ISptLogger, which escapes markup and allows one color per line, so the log file
/// only has SPT's own "Mod: Name Plate ... loaded" line. If drawing fails for any reason, one plain
/// line goes through the logger instead.
/// </summary>
[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public class StartupBanner(ISptLogger<StartupBanner> logger, IReadOnlyList<SptMod> loadedMods) : IOnLoad
{
    private static readonly (byte R, byte G, byte B)[] Rainbow =
    [
        (0xFF, 0x4D, 0x4D), (0xFF, 0x9F, 0x1C), (0xFF, 0xE1, 0x4D), (0x5B, 0xE3, 0x6B),
        (0x3D, 0xB9, 0xFF), (0x8B, 0x5C, 0xFF), (0xFF, 0x5F, 0xCB),
    ];

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var version = new ModMetadata().Version.ToString();
        var pluginFound = ClientPluginFound();
        try
        {
            AnsiConsole.Console.Markup(Banner(version, pluginFound));
        }
        catch (Exception)
        {
            logger.Info($"Name Plate {version} loaded" + (pluginFound ? "" : " (game plugin not found next to this server)"));
        }

        if (CommandName.Taken(loadedMods) is { } other)
        {
            logger.Warning($"Name Plate: {other.Name} is installed too and has 'spt {CommandName.Default}', so Name Plate's chat command is "
                + $"'spt {CommandName.Fallback}'. Name Plate does everything {other.Name} does; you can remove {other.Name}.");
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Is the BepInEx plugin in the game folder this server sits in (SPT 4.x: the server is in
    /// SPT_Runtime, the game one folder up)? A server on another machine, a Fika dedicated host for
    /// example, won't find it, and that's fine.
    /// </summary>
    private static bool ClientPluginFound() =>
        File.Exists(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "BepInEx", "plugins", "NamePlate", "NamePlate.Client.dll")));

    private static string Banner(string version, bool pluginFound) =>
        Gradient("Name Plate") + $" [grey]{Markup.Escape(version)}" + (pluginFound ? "" : " (game plugin not found next to this server)") + "[/]\n";

    /// <summary>Each letter in its own color along the rainbow; spaces stay plain.</summary>
    private static string Gradient(string text)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == ' ')
            {
                sb.Append(' ');
                continue;
            }

            var t = (double)i / (text.Length - 1) * (Rainbow.Length - 1);
            var k = Math.Min((int)t, Rainbow.Length - 2);
            var f = t - k;
            var (a, b) = (Rainbow[k], Rainbow[k + 1]);
            byte Mix(byte p, byte q) => (byte)Math.Round(p + (q - p) * f);
            sb.Append($"[bold #{Mix(a.R, b.R):X2}{Mix(a.G, b.G):X2}{Mix(a.B, b.B):X2}]").Append(Markup.Escape(text[i].ToString())).Append("[/]");
        }

        return sb.ToString();
    }
}
