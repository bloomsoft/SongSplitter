using System;
using System.IO;

namespace Mp3SongSplitter.Helpers
{
    /// <summary>
    /// Helper for file and directory manipulation and validation.
    /// </summary>
    public static class FileHelper
    {
        /// <summary>
        /// Validates that the input file exists, is not empty, and is readable.
        /// </summary>
        /// <param name="filePath">Path to the input file.</param>
        /// <exception cref="FileNotFoundException">Thrown if the file does not exist.</exception>
        /// <exception cref="InvalidDataException">Thrown if the file is empty.</exception>
        public static void ValidateInputFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("Input file path cannot be empty.", nameof(filePath));
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Input file not found: {filePath}");
            }

            var fileInfo = new FileInfo(filePath);
            if (fileInfo.Length == 0)
            {
                throw new InvalidDataException($"Input file is empty (0 bytes): {filePath}");
            }
        }

        /// <summary>
        /// Attempts to resolve the absolute path of the input file by searching:
        /// 1. The path relative to the current working directory.
        /// 2. The path relative to the application base directory.
        /// 3. The path relative to parent directories of the base directory (useful for IDE runtimes).
        /// </summary>
        /// <param name="filePath">The file path to resolve.</param>
        /// <returns>The resolved absolute path if found, or the original path.</returns>
        public static string ResolveInputFilePath(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return filePath;
            }

            // 1. Direct path check
            if (File.Exists(filePath))
            {
                return Path.GetFullPath(filePath);
            }

            // 2. Relative to base directory
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var pathInBase = Path.Combine(baseDir, filePath);
            if (File.Exists(pathInBase))
            {
                return Path.GetFullPath(pathInBase);
            }

            // 3. Walk up directories to find project root (useful when debugging from IDE)
            var currentDir = new DirectoryInfo(baseDir);
            while (currentDir != null)
            {
                var candidate = Path.Combine(currentDir.FullName, filePath);
                if (File.Exists(candidate))
                {
                    return Path.GetFullPath(candidate);
                }
                currentDir = currentDir.Parent;
            }

            // Fallback: return path as-is, validation will throw the appropriate error
            return filePath;
        }

        /// <summary>
        /// Ensures that the output directory exists. Creates it if missing.
        /// </summary>
        /// <param name="folderPath">The directory path.</param>
        public static void EnsureDirectoryExists(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                throw new ArgumentException("Output folder path cannot be empty.", nameof(folderPath));
            }

            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }
        }

        /// <summary>
        /// Generates the output file name based on the track number, extension, and pattern.
        /// </summary>
        /// <param name="songNumber">The song/track number.</param>
        /// <param name="pattern">The naming pattern ("Song000", "Song_000", "Track_000", "000").</param>
        /// <param name="extension">The output format extension (e.g., "mp3").</param>
        /// <returns>Formatted filename.</returns>
        public static string GenerateOutputFilename(int songNumber, string pattern, string extension)
        {
            var cleanExtension = extension.TrimStart('.').ToLowerInvariant();
            var suffix = $".{cleanExtension}";

            return pattern switch
            {
                "Song_000" => $"Song_{songNumber:D3}{suffix}",
                "Track_000" => $"Track_{songNumber:D3}{suffix}",
                "000" => $"{songNumber:D3}{suffix}",
                "Song000" or _ => $"Song{songNumber:D3}{suffix}",
            };
        }
    }
}
