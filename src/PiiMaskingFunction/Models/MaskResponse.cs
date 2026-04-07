using System.Collections.Generic;

namespace PiiMaskingFunction.Models;

public class MaskResponse
{
    public string MaskedTranscript { get; set; } = string.Empty;
    public List<PiiCategorySummary> PiiSummary { get; set; } = new();
}
