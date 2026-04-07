# Architecture

## Overview

This Azure Functions application receives a meeting transcript and returns the same text with all personally identifiable information (PII) replaced by category-based placeholders, e.g. `[Email]`, `[PhoneNumber]`.

## Flow Diagram

```
HTTP POST /api/pii-mask
        │
        ▼
┌─────────────────────┐
│   PiiMaskFunction   │  (Azure Functions HTTP Trigger)
│   – validate input  │
│   – 400 on error    │
└────────┬────────────┘
         │ transcript + language
         ▼
┌────────────────────────────────────────┐
│         PiiMaskingService              │
│  1. Call Azure AI Language             │
│     RecognizePiiEntitiesAsync()        │
│  2. Collect entity offsets/lengths     │
│  3. ApplyMasking()                     │
│     (right-to-left offset replacement) │
│  4. Build piiSummary (category counts) │
└────────┬───────────────────────────────┘
         │
         ▼
┌─────────────────────────────────────┐
│  Azure AI Language                  │
│  Text Analytics for PII             │
│  – Language: as provided (e.g. ja)  │
│  – Returns: entity list w/ offsets  │
└─────────────────────────────────────┘
         │ PiiEntityCollection
         │ (offset, length, category per entity)
         ▼
┌─────────────────────┐
│   HTTP 200 Response │
│  {                  │
│    maskedTranscript │
│    piiSummary       │
│  }                  │
└─────────────────────┘
```

## Component Responsibilities

| Component | Responsibility |
|---|---|
| `PiiMaskFunction` | HTTP trigger entry-point, input validation, error mapping |
| `PiiMaskingService` | Azure AI Language client calls, masking logic, summary aggregation |
| `TextAnalyticsClient` | Azure SDK – communicates with the Language service REST API |

## Error Handling

| Scenario | HTTP Status | Notes |
|---|---|---|
| `transcript` null / empty | 400 | Validated before any external call |
| Malformed JSON | 400 | Caught in deserialization |
| Azure AI Language failure | 500 | Exception logged internally; PII-free generic message returned |

## Security Notes

- Raw `transcript` text is never logged.
- `AZURE_LANGUAGE_ENDPOINT` and `AZURE_LANGUAGE_KEY` are read from environment variables only and never logged.
- Error responses contain no PII or internal details.
