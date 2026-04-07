using System;
using Azure;
using Azure.AI.TextAnalytics;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PiiMaskingFunction.Services;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices(services =>
    {
        string endpoint = Environment.GetEnvironmentVariable("AZURE_LANGUAGE_ENDPOINT")
            ?? throw new InvalidOperationException("AZURE_LANGUAGE_ENDPOINT is not configured.");
        string key = Environment.GetEnvironmentVariable("AZURE_LANGUAGE_KEY")
            ?? throw new InvalidOperationException("AZURE_LANGUAGE_KEY is not configured.");

        services.AddSingleton(new TextAnalyticsClient(
            new Uri(endpoint),
            new AzureKeyCredential(key)));

        services.AddScoped<IPiiMaskingService, PiiMaskingService>();
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
    })
    .Build();

host.Run();
