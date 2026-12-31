using System.Text.Json.Serialization;

namespace DKH.CustomerService.Application.CustomerProfiles.DataExchange;

/// <summary>
///     DTO for WishlistItem data exchange.
/// </summary>
public sealed class WishlistItemDto
{
    [JsonPropertyName("productId")]
    public Guid ProductId { get; set; }

    [JsonPropertyName("productSkuId")]
    public Guid? ProductSkuId { get; set; }

    [JsonPropertyName("addedAt")]
    public DateTime AddedAt { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}
