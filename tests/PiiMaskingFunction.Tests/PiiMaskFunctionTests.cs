using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Moq;
using PiiMaskingFunction.Models;
using PiiMaskingFunction.Services;
using PiiMaskingFunction.Tests.Helpers;
using Xunit;

namespace PiiMaskingFunction.Tests;

public class PiiMaskFunctionTests
{
    private readonly Mock<IPiiMaskingService> _mockService;
    private readonly Mock<ILogger<PiiMaskFunction>> _mockLogger;
    private readonly PiiMaskFunction _function;
    private readonly FunctionContext _functionContext;

    public PiiMaskFunctionTests()
    {
        _mockService = new Mock<IPiiMaskingService>();
        _mockLogger = new Mock<ILogger<PiiMaskFunction>>();
        _function = new PiiMaskFunction(_mockService.Object, _mockLogger.Object);

        var mockContext = new Mock<FunctionContext>();
        var mockServiceProvider = new Mock<IServiceProvider>();
        mockContext.Setup(c => c.InstanceServices).Returns(mockServiceProvider.Object);
        _functionContext = mockContext.Object;
    }

    [Fact]
    public async Task RunAsync_ValidRequest_Returns200WithMaskedTranscript()
    {
        // Arrange
        var body = JsonSerializer.Serialize(new { transcript = "Hello Alice.", language = "en" });
        var req = new TestHttpRequestData(_functionContext, body);

        var expectedResponse = new MaskResponse
        {
            MaskedTranscript = "Hello [Person].",
            PiiSummary = new List<PiiCategorySummary>
            {
                new PiiCategorySummary { Category = "Person", Count = 1 }
            }
        };
        _mockService
            .Setup(s => s.MaskPiiAsync("Hello Alice.", "en"))
            .ReturnsAsync(expectedResponse);

        // Act
        HttpResponseData response = await _function.RunAsync(req);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        response.Body.Position = 0;
        string responseBody = await new StreamReader(response.Body, Encoding.UTF8).ReadToEndAsync();
        var result = JsonSerializer.Deserialize<MaskResponse>(responseBody, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(result);
        Assert.Equal("Hello [Person].", result!.MaskedTranscript);
        Assert.Single(result.PiiSummary);
        Assert.Equal("Person", result.PiiSummary[0].Category);
        Assert.Equal(1, result.PiiSummary[0].Count);
    }

    [Fact]
    public async Task RunAsync_NullTranscript_Returns400()
    {
        // Arrange
        var body = JsonSerializer.Serialize(new { transcript = (string?)null, language = "en" });
        var req = new TestHttpRequestData(_functionContext, body);

        // Act
        HttpResponseData response = await _function.RunAsync(req);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _mockService.Verify(s => s.MaskPiiAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RunAsync_EmptyTranscript_Returns400()
    {
        // Arrange
        var body = JsonSerializer.Serialize(new { transcript = "   ", language = "en" });
        var req = new TestHttpRequestData(_functionContext, body);

        // Act
        HttpResponseData response = await _function.RunAsync(req);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _mockService.Verify(s => s.MaskPiiAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RunAsync_InvalidJson_Returns400()
    {
        // Arrange
        var req = new TestHttpRequestData(_functionContext, "not-valid-json{{");

        // Act
        HttpResponseData response = await _function.RunAsync(req);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RunAsync_ServiceThrows_Returns500WithoutPiiData()
    {
        // Arrange
        var body = JsonSerializer.Serialize(new { transcript = "Hello Alice.", language = "en" });
        var req = new TestHttpRequestData(_functionContext, body);

        _mockService
            .Setup(s => s.MaskPiiAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("Azure error"));

        // Act
        HttpResponseData response = await _function.RunAsync(req);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        response.Body.Position = 0;
        string responseBody = await new StreamReader(response.Body, Encoding.UTF8).ReadToEndAsync();

        // The error response must NOT contain PII data
        Assert.DoesNotContain("Alice", responseBody);
        Assert.DoesNotContain("Azure error", responseBody);
    }

    [Fact]
    public async Task RunAsync_MissingLanguage_DefaultsToEnglish()
    {
        // Arrange – language is omitted; the function should default to "en"
        var body = JsonSerializer.Serialize(new { transcript = "Hello world." });
        var req = new TestHttpRequestData(_functionContext, body);

        _mockService
            .Setup(s => s.MaskPiiAsync("Hello world.", "en"))
            .ReturnsAsync(new MaskResponse
            {
                MaskedTranscript = "Hello world.",
                PiiSummary = new List<PiiCategorySummary>()
            });

        // Act
        HttpResponseData response = await _function.RunAsync(req);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _mockService.Verify(s => s.MaskPiiAsync("Hello world.", "en"), Times.Once);
    }
}
