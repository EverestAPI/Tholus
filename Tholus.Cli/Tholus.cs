using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using ConsoleAppFramework;
using Spectre.Console;
using Tholus.Api;
using Tholus.Api.Models.Json;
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
            await ConsoleApp.RunAsync(args, GetEverestBuilds);
        }
        finally
        {
            Finalize();
        }
    }

    private static async Task GetEverestBuilds()
    {
        using HttpClient client = new();
        try
        {
            Stopwatch watch = Stopwatch.StartNew();
            EverestBuildInfo[] builds = await AnsiConsole.Status()
                .StartAsync("Downloading Everest build list...", _ => EverestBuildInfo.GetVersionList(client));
            watch.Stop();

            EverestBuildInfo latestBuild = builds[0];

            AnsiConsole.MarkupLineInterpolated($"Downloaded information about [blue]{builds.Length}[/] Everest builds in [blue]{watch.ElapsedMilliseconds}ms[/].");
            AnsiConsole.MarkupLineInterpolated($"The latest build number is [blue]{latestBuild.Version}[/], triggered on [blue]{latestBuild.Date:f}[/].");
            Logger.Info($"Downloaded information about {builds.Length} Everest builds in {watch.ElapsedMilliseconds}ms.");
            Logger.Info($"The latest build number is {latestBuild.Version}, triggered at {latestBuild.Date:O}.");

            if (!await AnsiConsole.ConfirmAsync("Save the build list?", defaultValue: false))
                return;

            while (true)
            {
                string filePath = Path.GetFullPath(await AnsiConsole.PromptAsync(
                    new TextPrompt<string>("Enter the path to save the results to.")
                        .DefaultValue("build-list.json")
                        .ShowDefaultValue()));

                try
                {
                    await JsonSerializer.SerializeAsync(File.OpenWrite(filePath), builds,
                        EverestBuildListSerializerContext.Default.EverestBuildInfoArray);
                    AnsiConsole.MarkupLineInterpolated($"Build list saved to [blue]\"{filePath}\"[/].");
                    Logger.Info($"Build list saved to \"{filePath}\".");
                    return;
                }
                catch (Exception e)
                {
                    AnsiConsole.MarkupLineInterpolated($"[red]An error occurred while saving the build list to \"{filePath}\".[/] Please try again.");
                    Logger.Error($"An error occurred while saving the build list to \"{filePath}\": {e}");
                }
            }
        }
        catch (Exception e)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]An error occurred while downloading the Everest build list.[/]");
            AnsiConsole.WriteException(e);
            Logger.Error($"An error occurred while downloading the Everest build list: {e}");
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
