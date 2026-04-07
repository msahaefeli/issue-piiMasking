using System;
using System.IO;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using PiiMaskingFunction.Models;
using PiiMaskingFunction.Services;

namespace PiiMaskingFunction;

public class PiiMaskFunction
{
    private readonly IPiiMaskingService _piiMaskingService;
    private readonly ILogger<PiiMaskFunction> _logger;

    public PiiMaskFunction(IPiiMaskingService piiMaskingService, ILogger<PiiMaskFunction> logger)
    {
        _piiMaskingService = piiMaskingService;
        _logger = logger;
    }

    [Function("pii-mask")]
    public async Task<HttpResponseData> RunAsync(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "pii-mask")] HttpRequestData req)
    {
        _logger.LogInformation("PII mask function triggered.");

        MaskRequest? request;
        try
        {
            string body = await new StreamReader(req.Body).ReadToEndAsync();
            request = JsonSerializer.Deserialize<MaskRequest>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException)
        {
            return await BadRequestAsync(req, "Invalid JSON format.");
        }

        if (request == null || string.IsNullOrWhiteSpace(request.Transcript))
        {
            return await BadRequestAsync(req, "The 'transcript' field is required and must not be empty.");
        }

        string language = string.IsNullOrWhiteSpace(request.Language) ? "en" : request.Language;

        MaskResponse response;
        try
        {
            response = await _piiMaskingService.MaskPiiAsync(request.Transcript, language);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while processing PII masking.");
            return await InternalServerErrorAsync(req, "An internal error occurred. Please try again later.");
        }

        var okResponse = req.CreateResponse(HttpStatusCode.OK);
        okResponse.Headers.Add("Content-Type", "application/json; charset=utf-8");
        await okResponse.WriteStringAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
        return okResponse;
    }

    private static async Task<HttpResponseData> BadRequestAsync(HttpRequestData req, string message)
    {
        var response = req.CreateResponse(HttpStatusCode.BadRequest);
        response.Headers.Add("Content-Type", "application/json; charset=utf-8");
        await response.WriteStringAsync(JsonSerializer.Serialize(new { error = message }));
        return response;
    }

    private static async Task<HttpResponseData> InternalServerErrorAsync(HttpRequestData req, string message)
    {
        var response = req.CreateResponse(HttpStatusCode.InternalServerError);
        response.Headers.Add("Content-Type", "application/json; charset=utf-8");
        await response.WriteStringAsync(JsonSerializer.Serialize(new { error = message }));
        return response;
    }
}
