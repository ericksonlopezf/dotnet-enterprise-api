// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Api.Extensions;
using EnterpriseApi.Application.Common.Interfaces;
using EricksonLopez.EnterpriseApi.Showcase.Levels;
using EricksonLopez.Hosting.Aspire;
using EricksonLopez.Transaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EricksonLopez.EnterpriseApi.Showcase;

/// <summary>
/// Provides the entry point and execution coordinator for the EricksonLopez.EnterpriseApi Showcase.
/// </summary>
public static class Program
{
    /// <summary>
    /// Runs the showcase in automated batch mode (<c>--all</c>/<c>-a</c> or redirected input),
    /// live HTTP host mode (<c>--api</c>/<c>--web</c>), or interactive console menu mode.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code <c>0</c> on success or <c>1</c> on failure.</returns>
    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        FluentValidation.ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("en-US");

        ILevel[] levels = CreateLevels();

        bool runWeb = Array.Exists(args, static a =>
            string.Equals(a, "--api", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "--web", StringComparison.OrdinalIgnoreCase));

        if (runWeb)
        {
            await RunLiveWebserverAsync(args);
            return 0;
        }

        bool runAll = Array.Exists(args, static a =>
            string.Equals(a, "--all", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "-a", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "all", StringComparison.OrdinalIgnoreCase));

        if (runAll || Console.IsInputRedirected)
        {
            return await RunAllLevelsAsync(levels);
        }

        while (true)
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }

            PrintHeader();
            Console.WriteLine(" Select a pedagogical level to execute:");
            Console.WriteLine(" ─────────────────────────────────────────────────────────────────────────────");
            foreach (var level in levels)
            {
                Console.WriteLine($" [{level.LevelNumber,2}] Level {level.LevelNumber:D2} — {level.Title}");
            }
            Console.WriteLine(" [ A] Run ALL levels sequentially");
            Console.WriteLine(" [ W] Start Live Web API HTTP Server");
            Console.WriteLine(" [ Q] Quit");
            Console.WriteLine(" ─────────────────────────────────────────────────────────────────────────────");
            Console.Write(" Enter an option: ");

            string? input = Console.ReadLine()?.Trim().ToUpperInvariant();
            if (input is null or "Q")
            {
                break;
            }

            try
            {
                if (input == "A")
                {
                    await RunAllLevelsAsync(levels);
                }
                else if (input == "W")
                {
                    await RunLiveWebserverAsync(args);
                    return 0;
                }
                else if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int selectedNumber) &&
                         Array.Find(levels, l => l.LevelNumber == selectedNumber) is { } selectedLevel)
                {
                    await selectedLevel.RunAsync();
                }
                else
                {
                    Console.WriteLine("Invalid option. Please try again.");
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[ERROR] Execution failure: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Console.ResetColor();
            }

            Console.WriteLine("\nPress ENTER to continue...");
            Console.ReadLine();
        }

        return 0;
    }

    private static ILevel[] CreateLevels()
    {
        ILevel[] levels =
        [
            new Level00_Conceptual(),
            new Level01_QuickStart(),
            new Level02_Configuration(),
            new Level03_RealWorldUseCases(),
            new Level04_AdvancedIntegration(),
            new Level05_BatchProcessing(),
            new Level06_ErrorHandling(),
            new Level07_Scalability(),
            new Level08_Customization(),
            new Level09_EcosystemComposition(),
            new Level10_EnterpriseArchitecture(),
            new Level11_ComprehensiveApiCoverage()
        ];

        return [.. levels.OrderBy(static l => l.LevelNumber)];
    }

    private static async Task<int> RunAllLevelsAsync(ILevel[] levels)
    {
        var totalSw = Stopwatch.StartNew();
        PrintHeader();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($" >> RUNNING FULL SHOWCASE SUITE (LEVELS 00 THROUGH {levels[^1].LevelNumber:D2}) <<\n");
        Console.ResetColor();

        try
        {
            foreach (var level in levels)
            {
                var levelSw = Stopwatch.StartNew();
                await level.RunAsync();
                levelSw.Stop();
                Console.WriteLine($"   [Timing] Level {level.LevelNumber:D2} completed in {levelSw.Elapsed.TotalMilliseconds:F2} ms");
            }

            totalSw.Stop();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("================================================================================");
            Console.WriteLine($" ✓ ENTERPRISE API SHOWCASE COMPLETED in {totalSw.Elapsed.TotalMilliseconds:F2} ms");
            Console.WriteLine("================================================================================\n");
            Console.ResetColor();
            return 0;
        }
        catch (Exception ex)
        {
            totalSw.Stop();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("================================================================================");
            Console.WriteLine($" ✗ ENTERPRISE API SHOWCASE FAILED after {totalSw.Elapsed.TotalMilliseconds:F2} ms: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            Console.WriteLine("================================================================================\n");
            Console.ResetColor();
            return 1;
        }
    }

    private static async Task RunLiveWebserverAsync(string[] args)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n[SERVER] Booting EricksonLopez.EnterpriseApi Live Minimal API Host...");
        Console.ResetColor();

        var ephemeralJwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var fallbackConfig = new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = ephemeralJwtKey,
            ["Jwt:Issuer"] = "https://ericksonlopez.dev",
            ["Jwt:Audience"] = "https://ericksonlopez.dev/api",
            ["Jwt:ExpiresMinutes"] = "60"
        };

        var builder = WebApplication.CreateBuilder(args);
        builder.Configuration.AddInMemoryCollection(fallbackConfig);
        builder.AddEcosystemServiceDefaults();
        builder.Services.AddApplication();
        builder.Services.AddAuth(builder.Configuration);
        builder.Services.AddOpenTelemetryObservability();
        builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();
        builder.Services.AddSingleton<ITransactionManager, InMemoryTransactionManager>();
        builder.Services.AddSingleton<ICurrentUser, MockCurrentUser>();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapDefaultEndpoints();
        app.MapProductEndpoints();

        await app.RunAsync();
    }

    private static void PrintHeader()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(@"
╔══════════════════════════════════════════════════════════════════════════════╗
║               ERICKSONLOPEZ.ENTERPRISEAPI — OFFICIAL SHOWCASE                ║
║           Executable Reference Implementation & Progressive API Guide        ║
╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.ResetColor();
    }
}
