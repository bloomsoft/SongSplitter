using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Mp3SongSplitter.Helpers;
using Mp3SongSplitter.Models;
using Mp3SongSplitter.Services;
using Xunit;

namespace Mp3SongSplitter.Tests
{
    public class SplitterTests
    {
        [Fact]
        public void TimeHelper_ToFFmpegTimeString_FormatsCorrectly()
        {
            // Arrange
            double seconds = 223.422;

            // Act
            var result = TimeHelper.ToFFmpegTimeString(seconds);

            // Assert
            Assert.Equal("00:03:43.422", result);
        }

        [Fact]
        public void TimeHelper_ParseToSeconds_ParsesCorrectly()
        {
            // Arrange
            string timeStr = "00:03:43.422";

            // Act
            var result = TimeHelper.ParseToSeconds(timeStr);

            // Assert
            Assert.Equal(223.422, result, 3);
        }

        [Fact]
        public void SilenceDetectionService_ParseSilenceLogs_ExtractsPeriodsCorrectly()
        {
            // Arrange
            var service = new SilenceDetectionService(
                new OptionsWrapper<SplitOptions>(new SplitOptions()), 
                NullLogger<SilenceDetectionService>.Instance
            );

            string sampleLog = @"
[silencedetect @ 0000021c35661440] silence_start: 223.422
[silencedetect @ 0000021c35661440] silence_end: 227.118 | silence_duration: 3.696
[silencedetect @ 0000021c35661440] silence_start: 467.556
[silencedetect @ 0000021c35661440] silence_end: 470.990 | silence_duration: 3.434
";

            // Act
            var silences = service.ParseSilenceLogs(sampleLog);

            // Assert
            Assert.Equal(2, silences.Count);
            Assert.Equal(223.422, silences[0].StartTime, 3);
            Assert.Equal(227.118, silences[0].EndTime, 3);
            Assert.Equal(467.556, silences[1].StartTime, 3);
            Assert.Equal(470.990, silences[1].EndTime, 3);
        }

        [Fact]
        public void SongCalculationService_CalculateSongSegments_RemovesSilenceCorrectly()
        {
            // Arrange
            var service = new SongCalculationService();
            var options = new SplitOptions { RemoveSilence = true, NamingPattern = "Song000", OutputFormat = "mp3", MergeSegmentsShorterThan = 0 };
            var silences = new List<SilenceInfo>
            {
                new SilenceInfo { StartTime = 10.0, EndTime = 12.0 }
            };
            double totalDuration = 30.0;

            // Act
            var segments = service.CalculateSongSegments(silences, totalDuration, options);

            // Assert
            Assert.Equal(2, segments.Count);

            // Song 1
            Assert.Equal(1, segments[0].SongNumber);
            Assert.Equal(0, segments[0].StartTime);
            Assert.Equal(10.0, segments[0].EndTime);
            Assert.Equal("Song001.mp3", segments[0].OutputFile);
            Assert.False(segments[0].HasLeadingSilence);
            Assert.False(segments[0].HasTrailingSilence);

            // Song 2
            Assert.Equal(2, segments[1].SongNumber);
            Assert.Equal(12.0, segments[1].StartTime);
            Assert.Equal(30.0, segments[1].EndTime);
            Assert.Equal("Song002.mp3", segments[1].OutputFile);
            Assert.False(segments[1].HasLeadingSilence);
            Assert.False(segments[1].HasTrailingSilence);
        }

        [Fact]
        public void SongCalculationService_CalculateSongSegments_KeepsSilenceCorrectly()
        {
            // Arrange
            var service = new SongCalculationService();
            var options = new SplitOptions { RemoveSilence = false, NamingPattern = "Track_000", OutputFormat = "wav", MergeSegmentsShorterThan = 0 };
            var silences = new List<SilenceInfo>
            {
                new SilenceInfo { StartTime = 10.0, EndTime = 12.0 }
            };
            double totalDuration = 30.0;

            // Act
            var segments = service.CalculateSongSegments(silences, totalDuration, options);

            // Assert
            Assert.Equal(2, segments.Count);

            // Song 1 (ends at midpoint of silence: 10 + 1 = 11)
            Assert.Equal(1, segments[0].SongNumber);
            Assert.Equal(0, segments[0].StartTime);
            Assert.Equal(11.0, segments[0].EndTime);
            Assert.Equal("Track_001.wav", segments[0].OutputFile);
            Assert.False(segments[0].HasLeadingSilence);
            Assert.True(segments[0].HasTrailingSilence);

            // Song 2 (starts at midpoint of silence: 11)
            Assert.Equal(2, segments[1].SongNumber);
            Assert.Equal(11.0, segments[1].StartTime);
            Assert.Equal(30.0, segments[1].EndTime);
            Assert.Equal("Track_002.wav", segments[1].OutputFile);
            Assert.True(segments[1].HasLeadingSilence);
            Assert.False(segments[1].HasTrailingSilence);
        }

        [Fact]
        public void SongCalculationService_CalculateSongSegments_MergesShortSegmentsCorrectly()
        {
            // Arrange
            var service = new SongCalculationService();
            var options = new SplitOptions { RemoveSilence = true, NamingPattern = "Song000", OutputFormat = "mp3" };
            
            // We want to mock silences to create:
            // Segment 1: 0 - 5 (5s, short)
            // Segment 2: 5 - 15 (10s, short)
            // Segment 3: 15 - 60 (45s, normal)
            // Segment 4: 60 - 65 (5s, short trailing)
            var silences = new List<SilenceInfo>
            {
                new SilenceInfo { StartTime = 5.0, EndTime = 5.0 },
                new SilenceInfo { StartTime = 15.0, EndTime = 15.0 },
                new SilenceInfo { StartTime = 60.0, EndTime = 60.0 }
            };
            double totalDuration = 65.0;

            // Act
            var segments = service.CalculateSongSegments(silences, totalDuration, options);

            // Assert
            // Seg 1 (5s) and Seg 2 (10s) should be merged into Seg 3 (45s) -> Combined track: 0 to 60.0
            // Seg 4 (5s) is a trailing short segment, it should be merged back into the combined track -> Combined track becomes: 0 to 65.0
            // So we should end up with exactly 1 track from 0 to 65.0.
            Assert.Single(segments);
            Assert.Equal(1, segments[0].SongNumber);
            Assert.Equal(0, segments[0].StartTime);
            Assert.Equal(65.0, segments[0].EndTime);
            Assert.Equal("Song001.mp3", segments[0].OutputFile);
        }
    }

    internal class OptionsWrapper<T> : IOptions<T> where T : class, new()
    {
        public OptionsWrapper(T value)
        {
            Value = value;
        }

        public T Value { get; }
    }
}
