using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Service to detect silence periods using FFmpeg's silencedetect filter.
    /// </summary>
    public class SilenceDetectionService : ISilenceDetectionService
    {
        private readonly SplitOptions _options;
        private readonly ILogger<SilenceDetectionService> _logger;

        public SilenceDetectionService(IOptions<SplitOptions> options, ILogger<SilenceDetectionService> logger)
        {
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public async Task<List<SilenceInfo>> DetectSilenceAsync(string inputFile, CancellationToken cancellationToken = default)
        {
            FileHelper.ValidateInputFile(inputFile);

            var ffmpegPath = _options.FFmpegPath;
            var threshold = _options.SilenceThreshold;
            var duration = _options.MinimumSilenceDuration;

            // Command: ffmpeg -i Album.mp3 -af silencedetect=noise=-35dB:d=2 -f null -
            var arguments = $"-i \"{inputFile}\" -af silencedetect=noise={threshold}:d={duration} -f null -";

            _logger.LogInformation("Running silence detection: {FFmpegPath} {Arguments}", ffmpegPath, arguments);

            var (exitCode, stdout, stderr) = await ProcessHelper.RunProcessAsync(ffmpegPath, arguments, cancellationToken).ConfigureAwait(false);

            // FFmpeg exits with 0 for null output format
            if (exitCode != 0)
            {
                _logger.LogWarning("Silence detection process exited with code {ExitCode}. Output: {StdErr}", exitCode, stderr);
            }

            var combinedLogs = stdout + "\n" + stderr;
            return ParseSilenceLogs(combinedLogs);
        }

        /// <summary>
        /// Parses the FFmpeg log output to extract silence start and end points.
        /// </summary>
        public List<SilenceInfo> ParseSilenceLogs(string logs)
        {
            var silences = new List<SilenceInfo>();
            
            // Regex to find start and end events:
            // [silencedetect @ ...] silence_start: 223.422
            // [silencedetect @ ...] silence_end: 227.118 | silence_duration: 3.696
            var startRegex = new Regex(@"silence_start:\s*([\d\.]+)", RegexOptions.Compiled);
            var endRegex = new Regex(@"silence_end:\s*([\d\.]+)", RegexOptions.Compiled);

            var lines = logs.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            SilenceInfo? currentSilence = null;

            foreach (var line in lines)
            {
                var startMatch = startRegex.Match(line);
                if (startMatch.Success)
                {
                    if (double.TryParse(startMatch.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var startVal))
                    {
                        if (currentSilence != null)
                        {
                            // If we get consecutive start events without end, close the previous one or log warning
                            _logger.LogWarning("Consecutive silence_start detected at {Time}. Closing previous silence.", startVal);
                            currentSilence.EndTime = startVal;
                            silences.Add(currentSilence);
                        }
                        currentSilence = new SilenceInfo { StartTime = startVal };
                    }
                    continue;
                }

                var endMatch = endRegex.Match(line);
                if (endMatch.Success)
                {
                    if (double.TryParse(endMatch.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var endVal))
                    {
                        if (currentSilence != null)
                        {
                            currentSilence.EndTime = endVal;
                            silences.Add(currentSilence);
                            currentSilence = null;
                        }
                        else
                        {
                            // Received end without start: could happen if silence starts at the very beginning
                            _logger.LogDebug("silence_end without corresponding start detected at {Time}. Creating silence starting at 0.", endVal);
                            silences.Add(new SilenceInfo { StartTime = 0, EndTime = endVal });
                        }
                    }
                }
            }

            // If we ended with a pending silence, close it at the end
            if (currentSilence != null)
            {
                // We don't know the exact end time here, it will be bounded by the song calculation service
                // using the total file duration. We will set it to -1 to flag it as "till EOF/pending".
                currentSilence.EndTime = -1;
                silences.Add(currentSilence);
            }

            _logger.LogInformation("Silence detection parsed {Count} silence intervals.", silences.Count);
            return silences;
        }
    }
}
