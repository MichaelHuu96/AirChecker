namespace AirChecker.Functions.Models;

public sealed class ReadingRecord
{
    public long Id { get; init; }
    public string DeviceId { get; init; } = string.Empty;
    public int Co2Ppm { get; init; }
    public double TemperatureC { get; init; }
    public double HumidityRh { get; init; }
    public string Timestamp { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = string.Empty;
}
