using System.Globalization;
using ConsoleAppFramework;
using Spectre.Console;
using Tholus.Api;
using Tholus.Cli.Config;
using Tholus.Cli.Logging;

namespace Tholus.Cli;

internal static class Tholus
{
    private static async Task Initialize()
    {
        await TholusConfig.ReadConfig();
    }

    internal static async Task Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        try
        {
            await Initialize();
            await ConsoleApp.RunAsync(args, GetCelesteVersion);
        }
        finally
        {
            Finalize();
        }
    }

    private static async Task GetCelesteVersion([Argument] string celestePath)
    {
        Logger.Info($"Retrieving the Celeste version in \"{celestePath}\"...");

        try
        {
            CelesteInstance instance = new(celestePath);
            CelesteVersion version = instance.GetVersion();
            AnsiConsole.MarkupLineInterpolated($"[green]Determined Celeste version:[/] {version}");
            Logger.Info($"Determined Celeste version: {version}.");
        }
        catch (Exception e)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]An error occurred while retrieving the Celeste version.[/]");
            AnsiConsole.WriteException(e);
            Logger.Error($"An error occurred while retrieving the Celeste version: {e}");
        }
    }

    // this is a static class lmao
    #pragma warning disable CS0465 // Introducing a 'Finalize' method can interfere with destructor invocation
    private static void Finalize()
    {
        Logger.FlushAndClose();
    }
    #pragma warning restore CS0465 // Introducing a 'Finalize' method can interfere with destructor invocation
}
