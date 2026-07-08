using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Mp3SongSplitter.Helpers
{
    /// <summary>
    /// Helper to execute external processes asynchronously and capture output.
    /// </summary>
    public static class ProcessHelper
    {
        /// <summary>
        /// Executes an external process and returns its stdout and stderr outputs.
        /// </summary>
        /// <param name="fileName">The executable path or name.</param>
        /// <param name="arguments">The command line arguments.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A tuple of (ExitCode, StdOut, StdErr).</returns>
        public static async Task<(int ExitCode, string StdOut, string StdErr)> RunProcessAsync(
            string fileName,
            string arguments,
            CancellationToken cancellationToken = default)
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            var stdoutBuilder = new StringBuilder();
            var stderrBuilder = new StringBuilder();

            using var stdoutSemaphore = new SemaphoreSlim(0);
            using var stderrSemaphore = new SemaphoreSlim(0);

            process.OutputDataReceived += (s, e) =>
            {
                if (e.Data == null)
                {
                    stdoutSemaphore.Release();
                }
                else
                {
                    stdoutBuilder.AppendLine(e.Data);
                }
            };

            process.ErrorDataReceived += (s, e) =>
            {
                if (e.Data == null)
                {
                    stderrSemaphore.Release();
                }
                else
                {
                    stderrBuilder.AppendLine(e.Data);
                }
            };

            if (!process.Start())
            {
                throw new InvalidOperationException($"Failed to start process: {fileName}");
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            var processExitedTask = process.WaitForExitAsync(cancellationToken);
            var stdoutTask = stdoutSemaphore.WaitAsync(cancellationToken);
            var stderrTask = stderrSemaphore.WaitAsync(cancellationToken);

            try
            {
                await Task.WhenAll(processExitedTask, stdoutTask, stderrTask).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
                catch
                {
                    // Ignore errors when killing
                }
                throw;
            }

            return (process.ExitCode, stdoutBuilder.ToString(), stderrBuilder.ToString());
        }
    }
}
