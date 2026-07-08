using System;
using System.IO;
using System.Text.RegularExpressions;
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
    /// Implementation of IFFmpegService using ProcessHelper to run FFmpeg.
    /// </summary>
    public class FFmpegService : IFFmpegService
    {
        private readonly SplitOptions _options;
        private readonly ILogger<FFmpegService> _logger;

        public FFmpegService(IOptions<SplitOptions> options, ILogger<FFmpegService> logger)
        {
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public async Task<bool> IsFFmpegAvailableAsync(CancellationToken cancellationToken = default)
        {
            var ffmpegPath = _options.FFmpegPath;
            _logger.LogDebug("Checking if FFmpeg is available at: {FFmpegPath}", ffmpegPath);

            try
            {
                // Run version check
                var (exitCode, stdout, stderr) = await ProcessHelper.RunProcessAsync(ffmpegPath, "-version", cancellationToken).ConfigureAwait(false);
                return exitCode == 0;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "FFmpeg is not available or failed to execute. Path: {FFmpegPath}", ffmpegPath);
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<double> GetDurationAsync(string inputFile, CancellationToken cancellationToken = default)
        {
            FileHelper.ValidateInputFile(inputFile);
            var ffmpegPath = _options.FFmpegPath;

            _logger.LogDebug("Querying duration for: {InputFile}", inputFile);

            // ffmpeg -i will print info to stderr and exit with non-zero (usually 1) because no output file is specified
            var (exitCode, stdout, stderr) = await ProcessHelper.RunProcessAsync(ffmpegPath, $"-i \"{inputFile}\"", cancellationToken).ConfigureAwait(false);
            
            var combinedOutput = stdout + "\n" + stderr;
            
            // Search for Duration: 00:00:00.00
            var match = Regex.Match(combinedOutput, @"Duration:\s*(\d{2}:\d{2}:\d{2}(?:\.\d+)?)");
            if (match.Success)
            {
                var durationStr = match.Groups[1].Value;
                if (TimeSpan.TryParse(durationStr, out var timeSpan))
                {
                    _logger.LogDebug("Detected duration: {Duration} seconds ({DurationStr})", timeSpan.TotalSeconds, durationStr);
                    return timeSpan.TotalSeconds;
                }
            }

            throw new InvalidDataException("Unable to parse file duration from FFmpeg output. Ensure the file is a valid audio file.");
        }

        /// <inheritdoc />
        public async Task SplitAudioAsync(string inputFile, string outputFile, double startTime, double duration, CancellationToken cancellationToken = default)
        {
            FileHelper.ValidateInputFile(inputFile);
            var ffmpegPath = _options.FFmpegPath;

            var startStr = TimeHelper.ToFFmpegTimeString(startTime);
            var durationStr = TimeHelper.ToFFmpegTimeString(duration);

            // Command: ffmpeg -y -ss {start} -t {duration} -i {input} -c copy {output}
            // Placing -ss before -i is faster as it seeks immediately (input-seeking).
            // Using -t specifies duration, -to specifies stop position. Let's use -t for exact duration splitting.
            var arguments = $"-y -ss {startStr} -t {durationStr} -i \"{inputFile}\" -c copy \"{outputFile}\"";

            _logger.LogInformation("Executing split command: {FFmpegPath} {Arguments}", ffmpegPath, arguments);

            var (exitCode, stdout, stderr) = await ProcessHelper.RunProcessAsync(ffmpegPath, arguments, cancellationToken).ConfigureAwait(false);

            if (exitCode != 0)
            {
                _logger.LogError("FFmpeg splitting failed with exit code {ExitCode}.\nError details: {StdErr}", exitCode, stderr);
                throw new InvalidOperationException($"FFmpeg failed to split file. Exit code: {exitCode}");
            }
        }
    }
}
