using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Mp3SongSplitter.Interfaces;
using Mp3SongSplitter.Models;
using Mp3SongSplitter.Services;
using Serilog;
using Serilog.Events;

namespace Mp3SongSplitter
{
    public static class Program
    {
        public static async Task<int> Main(string[] args)
        {
            // Set up configurations
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build();

            // Bind configuration to options
            var options = new SplitOptions();
            configuration.Bind(options);

            // Parse Command Line Arguments
            ParseCommandLineArgs(args, options);

            // Resolve paths robustly
            options.InputFile = Helpers.FileHelper.ResolveInputFilePath(options.InputFile);

            // Configure Serilog
            var serilogLevel = ParseLogLevel(options.LogLevel);
            
            // Ensure Logs folder exists
            Directory.CreateDirectory("Logs");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Is(serilogLevel)
                .WriteTo.File(
                    path: Path.Combine("Logs", "splitter.log"),
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}",
                    rollingInterval: RollingInterval.Infinite)
                .CreateLogger();

            // Setup Dependency Injection
            var services = new ServiceCollection();
            services.AddSingleton(configuration);
            services.AddSingleton<IOptions<SplitOptions>>(new OptionsWrapper<SplitOptions>(options));

            services.AddLogging(loggingBuilder =>
            {
                loggingBuilder.ClearProviders();
                loggingBuilder.AddSerilog(dispose: true);
            });

            services.AddSingleton<IFFmpegService, FFmpegService>();
            services.AddSingleton<ISilenceDetectionService, SilenceDetectionService>();
            services.AddSingleton<ISongCalculationService, SongCalculationService>();
            services.AddSingleton<ISongSplitService, SongSplitService>();

            using var serviceProvider = services.BuildServiceProvider();

            try
            {
                var splitService = serviceProvider.GetRequiredService<ISongSplitService>();
                await splitService.SplitAlbumAsync().ConfigureAwait(false);
                return 0;
            }
            catch (FileNotFoundException fnfEx)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[ERROR] File not found: {fnfEx.Message}");
                Console.ResetColor();
                Log.Error(fnfEx, "File not found error during execution.");
                return 1;
            }
            catch (InvalidDataException idEx)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[ERROR] Invalid data: {idEx.Message}");
                Console.ResetColor();
                Log.Error(idEx, "Invalid data structure error.");
                return 2;
            }
            catch (UnauthorizedAccessException uaEx)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[ERROR] Access Denied: {uaEx.Message}");
                Console.ResetColor();
                Log.Error(uaEx, "Access permission error during operation.");
                return 3;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[FATAL ERROR] An unexpected error occurred: {ex.Message}");
                Console.ResetColor();
                Log.Fatal(ex, "An unhandled exception occurred.");
                return 99;
            }
            finally
            {
                await Log.CloseAndFlushAsync();
            }
        }

        private static void ParseCommandLineArgs(string[] args, SplitOptions options)
        {
            if (args.Length == 0) return;

            // If the first argument does not start with "-", treat it as the input file path
            int startIndex = 0;
            if (!args[0].StartsWith("-"))
            {
                options.InputFile = args[0];
                startIndex = 1;
            }

            for (int i = startIndex; i < args.Length; i++)
            {
                var arg = args[i];
                if (!arg.Contains('=')) continue;

                var parts = arg.Split('=', 2);
                var key = parts[0].TrimStart('-').ToLowerInvariant();
                var value = parts[1];

                switch (key)
                {
                    case "input":
                    case "i":
                        options.InputFile = value;
                        break;
                    case "output":
                    case "o":
                        options.OutputFolder = value;
                        break;
                    case "ffmpeg":
                    case "f":
                        options.FFmpegPath = value;
                        break;
                    case "threshold":
                    case "t":
                        options.SilenceThreshold = value;
                        break;
                    case "duration":
                    case "d":
                        if (double.TryParse(value, out var d)) options.MinimumSilenceDuration = d;
                        break;
                    case "removesilence":
                    case "r":
                        if (bool.TryParse(value, out var r)) options.RemoveSilence = r;
                        break;
                    case "format":
                        options.OutputFormat = value;
                        break;
                    case "pattern":
                    case "p":
                        options.NamingPattern = value;
                        break;
                }
            }
        }

        private static LogEventLevel ParseLogLevel(string level)
        {
            return level.ToLowerInvariant() switch
            {
                "verbose" => LogEventLevel.Verbose,
                "debug" => LogEventLevel.Debug,
                "warning" => LogEventLevel.Warning,
                "error" => LogEventLevel.Error,
                "fatal" => LogEventLevel.Fatal,
                "information" or _ => LogEventLevel.Information
            };
        }
    }

    /// <summary>
    /// Lightweight IOptions wrapper for dependency injection.
    /// </summary>
    internal class OptionsWrapper<T> : IOptions<T> where T : class, new()
    {
        public OptionsWrapper(T value)
        {
            Value = value;
        }

        public T Value { get; }
    }
}
