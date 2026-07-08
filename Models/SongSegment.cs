namespace Mp3SongSplitter.Models
{
    /// <summary>
    /// Represents a calculated song segment to be extracted.
    /// </summary>
    public class SongSegment
    {
        /// <summary>
        /// Gets or sets the track number of the song.
        /// </summary>
        public int SongNumber { get; set; }

        /// <summary>
        /// Gets or sets the start time of the segment in seconds.
        /// </summary>
        public double StartTime { get; set; }

        /// <summary>
        /// Gets or sets the end time of the segment in seconds.
        /// </summary>
        public double EndTime { get; set; }

        /// <summary>
        /// Gets the duration of the segment in seconds.
        /// </summary>
        public double Duration => EndTime - StartTime;

        /// <summary>
        /// Gets or sets the target output filename.
        /// </summary>
        public string OutputFile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether this segment includes leading silence.
        /// </summary>
        public bool HasLeadingSilence { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this segment includes trailing silence.
        /// </summary>
        public bool HasTrailingSilence { get; set; }
    }
}
