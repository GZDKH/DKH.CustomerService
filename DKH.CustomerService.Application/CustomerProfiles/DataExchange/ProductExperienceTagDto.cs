using System.Text.Json.Serialization;

namespace DKH.CustomerService.Application.CustomerProfiles.DataExchange;

public sealed class ProductExperienceTagDto
{
    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;
}
