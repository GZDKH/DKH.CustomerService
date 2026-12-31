using System.Text.Json.Serialization;

namespace DKH.CustomerService.Application.CustomerProfiles.DataExchange;

/// <summary>Owner-only product collection item exported with its private experience.</summary>
public sealed class ProductCollectionItemDto
{
    [JsonPropertyName("id")]
    public Guid? Id { get; set; }
    [JsonPropertyName("productId")]
    public Guid ProductId { get; set; }
    [JsonPropertyName("productSkuId")]
    public Guid? ProductSkuId { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = "Own";
    [JsonPropertyName("notes")]
    public string? Notes { get; set; }
    [JsonPropertyName("rating")]
    public int? Rating { get; set; }
    [JsonPropertyName("addedAt")]
    public DateTimeOffset AddedAt { get; set; }
    [JsonPropertyName("experiencedAt")]
    public DateTimeOffset? ExperiencedAt { get; set; }
    [JsonPropertyName("personalText")]
    public string? PersonalText { get; set; }
    [JsonPropertyName("recommendation")]
    public string? Recommendation { get; set; }
    [JsonPropertyName("observations")]
    public ICollection<ProductExperienceObservationDto> Observations { get; set; } = [];
    [JsonPropertyName("tags")]
    public ICollection<ProductExperienceTagDto> Tags { get; set; } = [];
}
