using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AirChecker.Functions.Models;

public sealed class ReadingIn
{
    [JsonPropertyName("device_id")]
    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string DeviceId { get; init; } = string.Empty;

    [JsonPropertyName("co2_ppm")]
    [Range(0, 10000)]
    public int Co2Ppm { get; init; }

    [JsonPropertyName("temperature_c")]
    [Range(-40, 85)]
    public double TemperatureC { get; init; }

    [JsonPropertyName("humidity_rh")]
    [Range(0, 100)]
    public double HumidityRh { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; }
}
