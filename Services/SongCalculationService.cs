using System;
using System.Collections.Generic;
using Mp3SongSplitter.Helpers;
using Mp3SongSplitter.Interfaces;
using Mp3SongSplitter.Models;

namespace Mp3SongSplitter.Services
{
    /// <summary>
    /// Service to calculate individual song boundaries from silence intervals.
    /// </summary>
    public class SongCalculationService : ISongCalculationService
    {
        /// <inheritdoc />
        public List<SongSegment> CalculateSongSegments(List<SilenceInfo> silences, double totalDuration, SplitOptions options)
        {
            var segments = new List<SongSegment>();
            if (totalDuration <= 0)
            {
                return segments;
            }

            // Clean/filter silences: Ensure they are within bounds and chronological
            var validSilences = new List<SilenceInfo>();
            foreach (var silence in silences)
            {
                var s = silence.StartTime;
                var e = silence.EndTime;

                if (e < 0 || e > totalDuration)
                {
                    e = totalDuration;
                }

                if (s < 0) s = 0;
                if (s >= totalDuration) continue;
                if (e < s) continue;

                validSilences.Add(new SilenceInfo { StartTime = s, EndTime = e });
            }

            // If no silences were detected, the entire file is one song
            if (validSilences.Count == 0)
            {
                segments.Add(new SongSegment
                {
                    SongNumber = 1,
                    StartTime = 0,
                    EndTime = totalDuration,
                    OutputFile = FileHelper.GenerateOutputFilename(1, options.NamingPattern, options.OutputFormat),
                    HasLeadingSilence = false,
                    HasTrailingSilence = false
                });
                return segments;
            }

            int songNum = 1;

            // Compute boundaries
            for (int i = 0; i <= validSilences.Count; i++)
            {
                double currentSongStart;
                double currentSongEnd;
                bool hasLeadingSilence = false;
                bool hasTrailingSilence = false;

                // --- 1. Determine Start Time ---
                if (i == 0)
                {
                    // First song starts at 0
                    currentSongStart = 0;
                }
                else
                {
                    var prevSilence = validSilences[i - 1];
                    if (options.RemoveSilence)
                    {
                        currentSongStart = prevSilence.EndTime;
                    }
                    else
                    {
                        // Split the silence duration in half
                        currentSongStart = prevSilence.StartTime + (prevSilence.Duration / 2.0);
                        hasLeadingSilence = true;
                    }
                }

                // --- 2. Determine End Time ---
                if (i == validSilences.Count)
                {
                    // Last song ends at EOF
                    currentSongEnd = totalDuration;
                }
                else
                {
                    var nextSilence = validSilences[i];
                    if (options.RemoveSilence)
                    {
                        currentSongEnd = nextSilence.StartTime;
                    }
                    else
                    {
                        // Split the silence duration in half
                        currentSongEnd = nextSilence.StartTime + (nextSilence.Duration / 2.0);
                        hasTrailingSilence = true;
                    }
                }

                // Skip zero or negative duration segments (e.g. adjacent silences or silence at start/end)
                if (currentSongEnd - currentSongStart <= 0.05)
                {
                    continue;
                }

                segments.Add(new SongSegment
                {
                    SongNumber = songNum,
                    StartTime = currentSongStart,
                    EndTime = currentSongEnd,
                    OutputFile = FileHelper.GenerateOutputFilename(songNum, options.NamingPattern, options.OutputFormat),
                    HasLeadingSilence = hasLeadingSilence,
                    HasTrailingSilence = hasTrailingSilence
                });

                songNum++;
            }

            if (options.MergeSegmentsShorterThan <= 0)
            {
                return segments;
            }

            // Post-processing pass: Merge segments under configured threshold into the next valid track
            var mergedSegments = new List<SongSegment>();
            var pendingMerges = new List<SongSegment>();

            foreach (var segment in segments)
            {
                if (segment.Duration < options.MergeSegmentsShorterThan)
                {
                    pendingMerges.Add(segment);
                }
                else
                {
                    if (pendingMerges.Count > 0)
                    {
                        // Merge all pending short segments into this segment
                        var combinedSegment = new SongSegment
                        {
                            StartTime = pendingMerges[0].StartTime,
                            EndTime = segment.EndTime,
                            HasLeadingSilence = pendingMerges[0].HasLeadingSilence,
                            HasTrailingSilence = segment.HasTrailingSilence
                        };
                        mergedSegments.Add(combinedSegment);
                        pendingMerges.Clear();
                    }
                    else
                    {
                        mergedSegments.Add(segment);
                    }
                }
            }

            // Handle trailing pending short segments
            if (pendingMerges.Count > 0)
            {
                if (mergedSegments.Count > 0)
                {
                    // Merge them into the last valid segment
                    var lastSegment = mergedSegments[mergedSegments.Count - 1];
                    lastSegment.EndTime = pendingMerges[pendingMerges.Count - 1].EndTime;
                    lastSegment.HasTrailingSilence = pendingMerges[pendingMerges.Count - 1].HasTrailingSilence;
                }
                else
                {
                    // If all segments in the album were short, combine them into one single segment
                    var combinedSegment = new SongSegment
                    {
                        StartTime = pendingMerges[0].StartTime,
                        EndTime = pendingMerges[pendingMerges.Count - 1].EndTime,
                        HasLeadingSilence = pendingMerges[0].HasLeadingSilence,
                        HasTrailingSilence = pendingMerges[pendingMerges.Count - 1].HasTrailingSilence
                    };
                    mergedSegments.Add(combinedSegment);
                }
            }

            // Re-index song numbers and output filenames sequentially
            for (int k = 0; k < mergedSegments.Count; k++)
            {
                mergedSegments[k].SongNumber = k + 1;
                mergedSegments[k].OutputFile = FileHelper.GenerateOutputFilename(k + 1, options.NamingPattern, options.OutputFormat);
            }

            return mergedSegments;
        }
    }
}
