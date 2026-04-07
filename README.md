# PII Masking – Azure Functions (C#)

An Azure Functions HTTP endpoint that receives a meeting transcript, detects **personally identifiable information (PII)** using **Azure AI Language – Text Analytics for PII**, and returns the masked transcript together with a summary of detected PII categories.

---

## Endpoint

```
POST /api/pii-mask
```

### Request

```json
{
  "transcript": "田中さんのメールはtanaka@example.comです。電話番号は090-1234-5678です。",
  "language": "ja"
}
```

| Field | Type | Required | Description |
|---|---|---|---|
| `transcript` | string | ✓ | Full meeting transcript text |
| `language` | string | | BCP-47 language code passed to Azure AI Language (default: `en`) |

### Response – 200 OK

```json
{
  "maskedTranscript": "田中さんのメールは[Email]です。電話番号は[PhoneNumber]です。",
  "piiSummary": [
    { "category": "Email",       "count": 1 },
    { "category": "PhoneNumber", "count": 1 }
  ]
}
```

### Error Responses

| Status | Cause |
|---|---|
| 400 Bad Request | `transcript` is null / empty, or request body is not valid JSON |
| 500 Internal Server Error | Azure AI Language call failed (details logged internally only) |

---

## Local Development

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Azure Functions Core Tools v4](https://learn.microsoft.com/azure/azure-functions/functions-run-local)
- An **Azure AI Language** resource (or use a local emulator)

### Configuration

Copy `src/PiiMaskingFunction/local.settings.json.template` to `src/PiiMaskingFunction/local.settings.json` and fill in your values:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "AZURE_LANGUAGE_ENDPOINT": "https://<your-resource>.cognitiveservices.azure.com/",
    "AZURE_LANGUAGE_KEY": "<your-key>"
  }
}
```

> **Security note**: `local.settings.json` is listed in `.gitignore` and must never be committed.

### Run locally

```bash
cd src/PiiMaskingFunction
func start
```

### Run tests

```bash
cd tests/PiiMaskingFunction.Tests
dotnet test
```

---

## Repository Structure

```
├─ .github/
│  ├─ copilot-instructions.md
│  ├─ PULL_REQUEST_TEMPLATE.md
│  └─ ISSUE_TEMPLATE/
│     ├─ bug.md
│     └─ feature.md
├─ docs/
│  ├─ architecture.md       ← flow diagram, component responsibilities
│  └─ decisions.md          ← architectural decision records (ADRs)
├─ src/
│  └─ PiiMaskingFunction/   ← Azure Functions project (.NET 8 isolated worker)
├─ tests/
│  └─ PiiMaskingFunction.Tests/  ← xUnit unit tests
└─ README.md
```

---

## Security

- `transcript` raw data is **never written to logs**.
- `AZURE_LANGUAGE_KEY` and `AZURE_LANGUAGE_ENDPOINT` are read from environment variables and **never logged**.
- Error responses contain no PII or internal error details.

---

## Further Reading

- [docs/architecture.md](docs/architecture.md) – Flow diagram and component overview
- [docs/decisions.md](docs/decisions.md) – Why Azure AI Language? Why offset-based masking?
