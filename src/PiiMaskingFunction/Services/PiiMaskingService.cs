using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Azure;
using Azure.AI.TextAnalytics;
using Microsoft.Extensions.Logging;
using PiiMaskingFunction.Models;

[assembly: InternalsVisibleTo("PiiMaskingFunction.Tests")]

namespace PiiMaskingFunction.Services;

/// <summary>Lightweight representation of a detected PII entity used for masking.</summary>
internal sealed record EntitySpan(int Offset, int Length, string Category);

public class PiiMaskingService : IPiiMaskingService
{
    private readonly TextAnalyticsClient _client;
    private readonly ILogger<PiiMaskingService> _logger;

    public PiiMaskingService(TextAnalyticsClient client, ILogger<PiiMaskingService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<MaskResponse> MaskPiiAsync(string transcript, string language)
    {
        _logger.LogInformation("Calling Azure AI Language PII recognition. Language={Language}", language);

        PiiEntityCollection entities;
        try
        {
            Response<PiiEntityCollection> response =
                await _client.RecognizePiiEntitiesAsync(transcript, language);
            entities = response.Value;
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Azure AI Language call failed. Status={Status}", ex.Status);
            throw;
        }

        var spans = entities
            .Select(e => new EntitySpan(e.Offset, e.Length, e.Category.ToString()))
            .ToList();

        string maskedTranscript = ApplyMasking(transcript, spans);

        List<PiiCategorySummary> summary = spans
            .GroupBy(s => s.Category)
            .Select(g => new PiiCategorySummary { Category = g.Key, Count = g.Count() })
            .OrderBy(s => s.Category)
            .ToList();

        return new MaskResponse
        {
            MaskedTranscript = maskedTranscript,
            PiiSummary = summary
        };
    }

    /// <summary>
    /// Replaces each entity span in <paramref name="text"/> with a
    /// <c>[Category]</c> placeholder.  Entities are processed right-to-left so
    /// that earlier offsets remain valid after each substitution.
    /// </summary>
    internal static string ApplyMasking(string text, IEnumerable<EntitySpan> entities)
    {
        var sorted = entities
            .OrderByDescending(e => e.Offset)
            .ToList();

        var sb = new StringBuilder(text);
        foreach (var entity in sorted)
        {
            string mask = $"[{entity.Category}]";
            sb.Remove(entity.Offset, entity.Length);
            sb.Insert(entity.Offset, mask);
        }

        return sb.ToString();
    }
}
