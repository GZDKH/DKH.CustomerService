using System.Text.Json.Serialization;

namespace DKH.CustomerService.Application.CustomerProfiles.DataExchange;

public sealed class ProductExperienceObservationDto
{
    [JsonPropertyName("definitionId")]
    public Guid DefinitionId { get; set; }
    [JsonPropertyName("role")]
    public string Role { get; set; } = "Observation";
    [JsonPropertyName("valueType")]
    public string ValueType { get; set; } = "Text";
    [JsonPropertyName("textValue")]
    public string? TextValue { get; set; }
    [JsonPropertyName("decimalValue")]
    public double? DecimalValue { get; set; }
    [JsonPropertyName("integerValue")]
    public long? IntegerValue { get; set; }
    [JsonPropertyName("booleanValue")]
    public bool? BooleanValue { get; set; }
    [JsonPropertyName("unitCode")]
    public string? UnitCode { get; set; }
}
