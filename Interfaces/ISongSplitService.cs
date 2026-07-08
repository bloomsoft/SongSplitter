using System.Threading;
using System.Threading.Tasks;

namespace Mp3SongSplitter.Interfaces
{
    /// <summary>
    /// Service that orchestrates the overall album splitting process.
    /// </summary>
    public interface ISongSplitService
    {
        /// <summary>
        /// Runs the entire album splitting workflow: detection, calculation, splitting, and metadata generation.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task SplitAlbumAsync(CancellationToken cancellationToken = default);
    }
}
