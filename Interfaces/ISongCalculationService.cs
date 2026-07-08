using System.Collections.Generic;
using Mp3SongSplitter.Models;

namespace Mp3SongSplitter.Interfaces
{
    /// <summary>
    /// Service to calculate song segment boundaries from silence detection info and options.
    /// </summary>
    public interface ISongCalculationService
    {
        /// <summary>
        /// Calculates the start and end times for each individual song.
        /// </summary>
        /// <param name="silences">The list of detected silences.</param>
        /// <param name="totalDuration">The total duration of the original audio file.</param>
        /// <param name="options">Options determining output names and silence removal policy.</param>
        /// <returns>A list of song segments with boundaries computed.</returns>
        List<SongSegment> CalculateSongSegments(List<SilenceInfo> silences, double totalDuration, SplitOptions options);
    }
}
