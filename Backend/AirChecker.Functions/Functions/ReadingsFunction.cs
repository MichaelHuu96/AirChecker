using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using AirChecker.Functions.Data;
using AirChecker.Functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace AirChecker.Functions.Functions;

public sealed class ReadingsFunction
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ReadingRepository _repository;

    public ReadingsFunction(ReadingRepository repository)
    {
        _repository = repository;
    }

    [Function("CreateReading")]
    public async Task<HttpResponseData> CreateReading(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "readings")] HttpRequestData req)
    {
        ReadingIn? payload;
        try
        {
            payload = await JsonSerializer.DeserializeAsync<ReadingIn>(req.Body, JsonOptions);
        }
        catch (JsonException)
        {
            return await JsonResponse(req, HttpStatusCode.BadRequest, new { detail = "Invalid JSON payload" });
        }

        if (payload is null)
        {
            return await JsonResponse(req, HttpStatusCode.BadRequest, new { detail = "Request body is required" });
        }

        var validationErrors = Validate(payload);
        if (validationErrors.Count > 0)
        {
            return await JsonResponse(req, HttpStatusCode.BadRequest, new { detail = validationErrors });
        }

        var id = await _repository.InsertAsync(payload);
        return await JsonResponse(req, HttpStatusCode.OK, new { ok = true, id });
    }

    [Function("GetLatestReading")]
    public async Task<HttpResponseData> GetLatestReading(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "readings/latest")] HttpRequestData req)
    {
        var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
        var deviceId = query["device_id"];

        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return await JsonResponse(req, HttpStatusCode.BadRequest, new { detail = "device_id is required" });
        }

        var latest = await _repository.GetLatestAsync(deviceId);
        if (latest is null)
        {
            return await JsonResponse(req, HttpStatusCode.NotFound, new { detail = "No readings found for this device_id" });
        }

        return await JsonResponse(req, HttpStatusCode.OK, new
        {
            id = latest.Id,
            device_id = latest.DeviceId,
            co2_ppm = latest.Co2Ppm,
            temperature_c = latest.TemperatureC,
            humidity_rh = latest.HumidityRh,
            timestamp = latest.Timestamp,
            created_at = latest.CreatedAt
        });
    }

    [Function("GetReadings")]
    public async Task<HttpResponseData> GetReadings(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "readings")] HttpRequestData req)
    {
        var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
        var deviceId = query["device_id"];
        var limitRaw = query["limit"];

        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return await JsonResponse(req, HttpStatusCode.BadRequest, new { detail = "device_id is required" });
        }

        var limit = 100;
        if (!string.IsNullOrWhiteSpace(limitRaw) && int.TryParse(limitRaw, out var parsed))
        {
            limit = Math.Clamp(parsed, 1, 1000);
        }

        var readings = await _repository.GetReadingsAsync(deviceId, limit);
        return await JsonResponse(req, HttpStatusCode.OK, new
        {
            device_id = deviceId,
            count = readings.Count,
            readings = readings.Select(r => new
            {
                id = r.Id,
                device_id = r.DeviceId,
                co2_ppm = r.Co2Ppm,
                temperature_c = r.TemperatureC,
                humidity_rh = r.HumidityRh,
                timestamp = r.Timestamp,
                created_at = r.CreatedAt
            })
        });
    }

    private static List<string> Validate(ReadingIn model)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(model, null, null);
        Validator.TryValidateObject(model, context, results, true);
        return results.Select(r => r.ErrorMessage ?? "Invalid value").ToList();
    }

    private static async Task<HttpResponseData> JsonResponse(HttpRequestData req, HttpStatusCode status, object body)
    {
        var response = req.CreateResponse(status);
        await response.WriteAsJsonAsync(body);
        return response;
    }
}
