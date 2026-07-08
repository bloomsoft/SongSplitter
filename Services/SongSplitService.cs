using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Mp3SongSplitter.Helpers;
using Mp3SongSplitter.Interfaces;
using Mp3SongSplitter.Models;

namespace Mp3SongSplitter.Services
{
    /// <summary>
    /// Orchestrator service to perform the overall MP3 splitting process.
    /// </summary>
    public class SongSplitService : ISongSplitService
    {
        private readonly SplitOptions _options;
        private readonly IFFmpegService _ffmpegService;
        private readonly ISilenceDetectionService _silenceDetectionService;
        private readonly ISongCalculationService _songCalculationService;
        private readonly ILogger<SongSplitService> _logger;

        public SongSplitService(
            IOptions<SplitOptions> options,
            IFFmpegService ffmpegService,
            ISilenceDetectionService silenceDetectionService,
            ISongCalculationService songCalculationService,
            ILogger<SongSplitService> logger)
        {
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
            _ffmpegService = ffmpegService ?? throw new ArgumentNullException(nameof(ffmpegService));
            _silenceDetectionService = silenceDetectionService ?? throw new ArgumentNullException(nameof(silenceDetectionService));
            _songCalculationService = songCalculationService ?? throw new ArgumentNullException(nameof(songCalculationService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public async Task SplitAlbumAsync(CancellationToken cancellationToken = default)
        {
            var stopwatch = Stopwatch.StartNew();

            Console.WriteLine($"Loading Album: {Path.GetFileName(_options.InputFile)}...");
            _logger.LogInformation("Starting album split process for: {InputFile}", _options.InputFile);

            // Step 0: Initial Validations
            FileHelper.ValidateInputFile(_options.InputFile);
            FileHelper.EnsureDirectoryExists(_options.OutputFolder);

            if (!await _ffmpegService.IsFFmpegAvailableAsync(cancellationToken).ConfigureAwait(false))
            {
                var error = $"FFmpeg executable not found or not working at configured path: '{_options.FFmpegPath}'. Ensure FFmpeg is installed and the path is correct.";
                _logger.LogError(error);
                throw new FileNotFoundException(error);
            }

            // Step 1: Detect Silence
            Console.WriteLine("Detecting Silence...");
            var silences = await _silenceDetectionService.DetectSilenceAsync(_options.InputFile, cancellationToken).ConfigureAwait(false);

            // Step 2: Get Total Duration
            var totalDuration = await _ffmpegService.GetDurationAsync(_options.InputFile, cancellationToken).ConfigureAwait(false);

            // Step 3: Calculate Song Segments
            var segments = _songCalculationService.CalculateSongSegments(silences, totalDuration, _options);

            Console.WriteLine($"Found {segments.Count} Songs");
            _logger.LogInformation("Calculated {Count} song segments.", segments.Count);

            if (segments.Count == 0)
            {
                Console.WriteLine("No song segments found.");
                return;
            }

            // Step 4: Split Songs
            foreach (var segment in segments)
            {
                cancellationToken.ThrowIfCancellationRequested();

                Console.WriteLine("----------------------------------");
                Console.WriteLine($"Song {segment.SongNumber:D3}");
                Console.WriteLine("Start");
                Console.WriteLine(TimeHelper.ToDisplayString(segment.StartTime));
                Console.WriteLine("End");
                Console.WriteLine(TimeHelper.ToDisplayString(segment.EndTime));
                Console.WriteLine("Splitting...");

                var targetPath = Path.Combine(_options.OutputFolder, segment.OutputFile);

                _logger.LogInformation("Splitting Song {Num}: {Start} - {End} -> {Path}", 
                    segment.SongNumber, segment.StartTime, segment.EndTime, targetPath);

                var splitStopwatch = Stopwatch.StartNew();
                await _ffmpegService.SplitAudioAsync(
                    _options.InputFile,
                    targetPath,
                    segment.StartTime,
                    segment.Duration,
                    cancellationToken
                ).ConfigureAwait(false);
                splitStopwatch.Stop();

                Console.WriteLine("Completed");
                _logger.LogInformation("Completed splitting Song {Num} in {Ms}ms", segment.SongNumber, splitStopwatch.ElapsedMilliseconds);
            }

            Console.WriteLine("----------------------------------");

            // Step 5: Generate Metadata
            await GenerateMetadataAsync(segments, cancellationToken).ConfigureAwait(false);

            stopwatch.Stop();
            _logger.LogInformation("Album split successfully finished in {Duration}.", stopwatch.Elapsed);

            Console.WriteLine("Done");
            Console.WriteLine("Output Folder");
            Console.WriteLine($"{Path.GetFullPath(_options.OutputFolder)}\\");
        }

        private async Task GenerateMetadataAsync(List<SongSegment> segments, CancellationToken cancellationToken)
        {
            var jsonPath = Path.Combine(_options.OutputFolder, "metadata.json");
            var csvPath = Path.Combine(_options.OutputFolder, "songs.csv");

            _logger.LogInformation("Generating metadata files at {JsonPath} and {CsvPath}", jsonPath, csvPath);

            // Create JSON structure
            var jsonList = new List<object>();
            foreach (var segment in segments)
            {
                jsonList.Add(new
                {
                    SongNumber = segment.SongNumber,
                    File = segment.OutputFile,
                    Start = TimeHelper.ToFFmpegTimeString(segment.StartTime),
                    End = TimeHelper.ToFFmpegTimeString(segment.EndTime),
                    Duration = TimeHelper.ToFFmpegTimeString(segment.Duration)
                });
            }

            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            var jsonContent = JsonSerializer.Serialize(jsonList, jsonOptions);
            await File.WriteAllTextAsync(jsonPath, jsonContent, Encoding.UTF8, cancellationToken).ConfigureAwait(false);

            // Create CSV structure
            var csvBuilder = new StringBuilder();
            csvBuilder.AppendLine("SongNumber,File,Start,End,Duration");
            foreach (var segment in segments)
            {
                var line = $"{segment.SongNumber},\"{segment.OutputFile}\",\"{TimeHelper.ToFFmpegTimeString(segment.StartTime)}\",\"{TimeHelper.ToFFmpegTimeString(segment.EndTime)}\",\"{TimeHelper.ToFFmpegTimeString(segment.Duration)}\"";
                csvBuilder.AppendLine(line);
            }

            await File.WriteAllTextAsync(csvPath, csvBuilder.ToString(), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        }
    }
}
