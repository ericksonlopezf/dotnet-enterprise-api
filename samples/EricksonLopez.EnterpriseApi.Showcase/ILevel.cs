// Copyright © Erickson Lopez. MIT License.
using System.Threading.Tasks;

namespace EricksonLopez.EnterpriseApi.Showcase;

/// <summary>
/// Defines a contract for a runnable progressive learning level.
/// </summary>
public interface ILevel
{
    /// <summary>
    /// Gets the unique integer index of the pedagogical level (0 to 11).
    /// </summary>
    int LevelNumber { get; }

    /// <summary>
    /// Gets the descriptive title of the pedagogical level.
    /// </summary>
    string Title { get; }

    /// <summary>
    /// Executes the level demonstration asynchronously.
    /// </summary>
    /// <returns>A task representing the asynchronous demonstration.</returns>
    Task RunAsync();
}
