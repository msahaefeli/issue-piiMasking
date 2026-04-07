# Copilot Instructions

## Project Overview
This repository implements an Azure Functions (C#, .NET 8) endpoint that masks PII in meeting transcripts using Azure AI Language – Text Analytics for PII.

## Key Conventions
- Use **Azure.AI.TextAnalytics** SDK for PII entity recognition.
- The function must **never log** `transcript` raw data, Azure keys, or endpoints.
- Error responses must **never contain PII** or internal error details.
- PII is masked as `[{Category}]` using the offset/length returned by the Azure API.
- Masking is applied **right-to-left** (descending offset) to preserve offsets.
- `AZURE_LANGUAGE_ENDPOINT` and `AZURE_LANGUAGE_KEY` are loaded from environment variables.

## Testing
Run tests with:
```bash
cd tests/PiiMaskingFunction.Tests && dotnet test
```
