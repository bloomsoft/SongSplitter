using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mp3SongSplitter.Models;

namespace Mp3SongSplitter.Interfaces
{
    /// <summary>
    /// Service for detecting silence periods in an audio file using FFmpeg.
    /// </summary>
    public interface ISilenceDetectionService
    {
        /// <summary>
        /// Detects silence intervals in the given audio file based on options.
        /// </summary>
        /// <param name="inputFile">The source audio file path.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A list of detected silence intervals.</returns>
        Task<List<SilenceInfo>> DetectSilenceAsync(string inputFile, CancellationToken cancellationToken = default);
    }
}
