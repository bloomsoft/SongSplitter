using System;
using System.Globalization;

namespace Mp3SongSplitter.Helpers
{
    /// <summary>
    /// Helper class for handling time conversions between seconds and string formats.
    /// </summary>
    public static class TimeHelper
    {
        /// <summary>
        /// Formats seconds into the standard FFmpeg duration format: "hh:mm:ss.fff".
        /// </summary>
        /// <param name="seconds">The duration in seconds.</param>
        /// <returns>Formatted time string.</returns>
        public static string ToFFmpegTimeString(double seconds)
        {
            if (seconds < 0) seconds = 0;
            var timeSpan = TimeSpan.FromSeconds(seconds);
            return timeSpan.ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats seconds into a human-readable format: "hh:mm:ss" or "mm:ss.fff" depending on duration.
        /// </summary>
        /// <param name="seconds">The duration in seconds.</param>
        /// <returns>Formatted display string.</returns>
        public static string ToDisplayString(double seconds)
        {
            if (seconds < 0) seconds = 0;
            var timeSpan = TimeSpan.FromSeconds(seconds);
            if (timeSpan.TotalHours >= 1)
            {
                return timeSpan.ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture);
            }
            return timeSpan.ToString(@"mm\:ss\.fff", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Formats seconds into the short duration display: "hh:mm:ss".
        /// </summary>
        /// <param name="seconds">The duration in seconds.</param>
        /// <returns>Formatted short display string.</returns>
        public static string ToShortDisplayString(double seconds)
        {
            if (seconds < 0) seconds = 0;
            var timeSpan = TimeSpan.FromSeconds(seconds);
            return timeSpan.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Parses time in "hh:mm:ss.fff" or similar format to seconds.
        /// </summary>
        /// <param name="timeStr">The formatted time string.</param>
        /// <returns>Time in seconds, or 0 if parsing fails.</returns>
        public static double ParseToSeconds(string timeStr)
        {
            if (TimeSpan.TryParse(timeStr, CultureInfo.InvariantCulture, out var timeSpan))
            {
                return timeSpan.TotalSeconds;
            }
            return 0;
        }
    }
}
