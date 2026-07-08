using System.Threading;
using System.Threading.Tasks;

namespace Mp3SongSplitter.Interfaces
{
    /// <summary>
    /// Interface for executing commands on the external FFmpeg tool.
    /// </summary>
    public interface IFFmpegService
    {
        /// <summary>
        /// Checks if FFmpeg executable exists and is runnable.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True if available, false otherwise.</returns>
        Task<bool> IsFFmpegAvailableAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the total duration of an audio file in seconds.
        /// </summary>
        /// <param name="inputFile">Path to the audio file.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Duration in seconds.</returns>
        Task<double> GetDurationAsync(string inputFile, CancellationToken cancellationToken = default);

        /// <summary>
        /// Splits a portion of the audio file into a new file.
        /// </summary>
        /// <param name="inputFile">The source file path.</param>
        /// <param name="outputFile">The target file path.</param>
        /// <param name="startTime">The starting position in seconds.</param>
        /// <param name="duration">The duration to extract in seconds.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task SplitAudioAsync(string inputFile, string outputFile, double startTime, double duration, CancellationToken cancellationToken = default);
    }
}
