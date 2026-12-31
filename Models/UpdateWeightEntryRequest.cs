namespace FitnessApi.Models;

/// <summary>
/// The data a client provides to replace a weight entry. It takes the same fields as creating one;
/// the ID comes from the URL.
/// </summary>
public class UpdateWeightEntryRequest : CreateWeightEntryRequest
{
}
