namespace Mp3SongSplitter.Models
{
    /// <summary>
    /// Configuration options for the MP3 Song Splitter application.
    /// </summary>
    public class SplitOptions
    {
        /// <summary>
        /// Gets or sets the path to the FFmpeg executable.
        /// </summary>
        public string FFmpegPath { get; set; } = "ffmpeg";

        /// <summary>
        /// Gets or sets the input MP3 file path.
        /// </summary>
        public string InputFile { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the destination folder for the split MP3 files.
        /// </summary>
        public string OutputFolder { get; set; } = "Output";

        /// <summary>
        /// Gets or sets the threshold (in dB) below which audio is considered silent. E.g., "-35dB".
        /// </summary>
        public string SilenceThreshold { get; set; } = "-35dB";

        /// <summary>
        /// Gets or sets the minimum duration of silence (in seconds) to detect a song boundary.
        /// </summary>
        public double MinimumSilenceDuration { get; set; } = 2.0;

        /// <summary>
        /// Gets or sets a value indicating whether to remove silence between tracks.
        /// If false, the silence will be appended/prepended or shared.
        /// </summary>
        public bool RemoveSilence { get; set; } = true;

        /// <summary>
        /// Gets or sets the output audio format (e.g., "mp3", "wav").
        /// </summary>
        public string OutputFormat { get; set; } = "mp3";

        /// <summary>
        /// Gets or sets the logging level.
        /// </summary>
        public string LogLevel { get; set; } = "Information";

        /// <summary>
        /// Gets or sets the naming pattern for output files.
        /// Options: "Song_000", "Track_000", "000", "Song000".
        /// Default is "Song000".
        /// </summary>
        public string NamingPattern { get; set; } = "Song000";

        /// <summary>
        /// Gets or sets the duration in seconds under which segments are merged into the next track.
        /// Default is 20.0 seconds. Set to 0 to disable merging.
        /// </summary>
        public double MergeSegmentsShorterThan { get; set; } = 20.0;
    }
}
