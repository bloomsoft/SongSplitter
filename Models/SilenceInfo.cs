namespace Mp3SongSplitter.Models
{
    /// <summary>
    /// Represents details about a detected silence period.
    /// </summary>
    public class SilenceInfo
    {
        /// <summary>
        /// Gets or sets the start time of the silence in seconds.
        /// </summary>
        public double StartTime { get; set; }

        /// <summary>
        /// Gets or sets the end time of the silence in seconds.
        /// </summary>
        public double EndTime { get; set; }

        /// <summary>
        /// Gets the duration of the silence in seconds.
        /// </summary>
        public double Duration => EndTime - StartTime;
    }
}
