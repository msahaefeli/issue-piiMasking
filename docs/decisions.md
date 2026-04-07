# Architectural Decision Records

## ADR-001: Use Azure AI Language – Text Analytics for PII

### Status
Accepted

### Context
The feature requires detecting and masking PII entities in Japanese and English meeting transcripts before passing the text to an LLM. We evaluated several options:

1. **Regex / rule-based approaches** – Fast but limited to known patterns; poor for named entities and culturally-specific PII (e.g. Japanese names, addresses).
2. **Open-source NLP libraries** – Would require hosting and maintaining a model; adds operational burden.
3. **Azure AI Language – Text Analytics for PII** – Fully managed service with multilingual support, predefined entity categories, and a simple SDK interface.

### Decision
We use **Azure AI Language – Text Analytics for PII** via the `Azure.AI.TextAnalytics` .NET SDK.

### Consequences
- No model hosting or fine-tuning required.
- Multilingual support (Japanese, English, and many others) out of the box.
- Service costs are incurred per API call.
- Requires `AZURE_LANGUAGE_ENDPOINT` and `AZURE_LANGUAGE_KEY` configuration.

---

## ADR-002: Offset-Based Masking

### Status
Accepted

### Context
The API returns entities with `Offset` (character position) and `Length` for each detected PII item. Two approaches for substitution were considered:

1. **Regex replacement** – Would require escaping the matched text and risks replacing unintended occurrences.
2. **Offset-based replacement** – Use the exact character range returned by the API to replace only the detected span.

### Decision
We use **offset-based masking**: entities are sorted in descending offset order, and each span is replaced with `[{Category}]` using `StringBuilder.Remove` + `StringBuilder.Insert`. Processing right-to-left ensures earlier offsets remain valid after each substitution.

### Consequences
- Precise replacement without ambiguity.
- Preserves all surrounding text, punctuation, and whitespace.
- Correctly handles multiple entities of the same category.
- Dependent on offset accuracy from the Azure API (which is measured in UTF-16 code units, matching .NET `string` indexing).

---

## ADR-003: .NET Isolated Worker Model for Azure Functions

### Status
Accepted

### Context
Azure Functions for .NET supports two hosting models:

1. **In-process** – Runs in the same process as the Functions host; tightly coupled to host runtime.
2. **Isolated worker process** – Runs in a separate worker process; decoupled from host, supports .NET 8+.

### Decision
We use the **isolated worker process model** (`Microsoft.Azure.Functions.Worker`) to support .NET 8 and future .NET versions without dependency on the Functions host's runtime version.

### Consequences
- Full control over the .NET runtime version.
- `HttpRequestData` / `HttpResponseData` abstractions instead of `HttpRequest` / `IActionResult`.
- Slightly more boilerplate in `Program.cs` for DI setup.
