using System.ComponentModel.DataAnnotations;

namespace FitnessApi.Models;

/// <summary>
/// The data a client provides to create a weight entry.
/// </summary>
public class CreateWeightEntryRequest
{
    // The int overload of Range rounds the weight before comparing it, so 600.5 would pass.
    [Range(typeof(decimal), "1", "600", ErrorMessage = "Weight must be between 1 and 600.")]
    public decimal Weight { get; set; }

    /// <summary>
    /// When the weight was recorded, including a UTC offset (for example "Z" or "+02:00").
    /// </summary>
    [Required]
    public DateTime? RecordedAt { get; set; }

    public string? Notes { get; set; }
}
