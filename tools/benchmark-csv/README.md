# benchmarks-to-csv

A single-file C# script (`.csx`) that fetches the **Azure AI Foundry model
benchmarks** JSON and flattens it into a **CSV of models** with accuracy, cost,
latency and capability / "agent feature" columns.

Source data:
<https://ai.azure.com/modelcache/benchmarks/en/prod/indexEntitiesResponse/benchmarks.json>

## What it produces

One row per model. Columns:

| Column | Meaning |
|---|---|
| `model`, `registry`, `version`, `model_asset_id` | Model identity (`azure_model_name`, `azure_registry_name`, …) |
| `tasks` | Inference tasks / agent features, e.g. `chat-completion`, `groundedness` (`;`-joined) |
| `leaderboards` | Benchmark categories the model appears in, e.g. `coding;qa;reasoning` |
| `num_benchmarks` | Number of accuracy benchmarks aggregated |
| `avg_accuracy` | Mean accuracy across all benchmarks (fraction 0–1) |
| `accuracy_<leaderboard>` | **Per-feature accuracy**, one column per leaderboard — `accuracy_reasoning`, `accuracy_coding`, `accuracy_qa`, `accuracy_general_knowledge`, … (discovered dynamically) |
| `input_cost_per_1M_usd`, `output_cost_per_1M_usd`, `total_cost_per_1M_usd` | Pricing from the model's `text_cost` row |
| `quality_benchmark_cost_usd` | Cost to run the full quality benchmark suite |
| `total_benchmark_run_cost_usd` | Sum of `benchmark_run_cost_usd` across all rows |
| `total_input_tokens`, `total_output_tokens`, `total_reasoning_tokens` | Token totals |
| `uses_reasoning` | `true` if the model emitted reasoning tokens |
| `latency_<metric>` | **Latency / throughput**, one column per performance metric — populated only when the data contains performance rows (see note below) |

> The desired **"agent features like chat completions, reasoning, groundedness"**
> map onto the data as `task` values (→ `tasks` column) and `dataset_leaderboard`
> values (→ per-feature `accuracy_*` columns). Both are discovered dynamically, so
> new tasks/leaderboards (including `groundedness`) appear automatically.

### About latency

The benchmarks feed is organised as one entity per *(model, dataset)* result,
tagged by `evaluation_type` (`text_generation` for accuracy, `text_cost` for
pricing). Latency lives in performance rows. The script captures **any** numeric
metric that looks like latency/throughput (or any metric on a
`text_performance`/latency row) into `latency_*` columns. If the fetched data has
no such rows, those columns are omitted and a note is printed — the rest of the
CSV is still produced.

## Requirements

- [.NET SDK](https://dotnet.microsoft.com/download) 8.0 or newer
- [`dotnet-script`](https://github.com/dotnet-script/dotnet-script):
  ```bash
  dotnet tool install -g dotnet-script
  ```

No NuGet packages are needed — the script uses only `System.Net.Http` and
`System.Text.Json` from the framework.

## Usage

```bash
# Fetch live and write models.csv
dotnet-script benchmarks-to-csv.csx

# Custom output path
dotnet-script benchmarks-to-csv.csx -- -o foundry-models.csv

# Read a local JSON file instead of fetching
dotnet-script benchmarks-to-csv.csx -- -i sample.json -o models.csv

# Also emit a detailed one-row-per-benchmark CSV
dotnet-script benchmarks-to-csv.csx -- --long benchmarks-long.csv
```

> The `--` separates `dotnet-script`'s own arguments from the script's. When in
> doubt, always put script options after `--`.

Options:

| Option | Default | Description |
|---|---|---|
| `-i`, `--input <url\|file>` | the Azure Foundry URL | Source JSON — an `http(s)` URL or a local file path |
| `-o`, `--output <file>` | `models.csv` | Per-model CSV output path |
| `--long <file>` | *(off)* | Also write one row per *(model, dataset)* benchmark |
| `-h`, `--help` | | Show help |

The downloader honours the standard `HTTPS_PROXY`/`ALL_PROXY` environment
variables (via `HttpClient.DefaultProxy`).

## Example

Running against [`sample.json`](sample.json) (one model, Kimi-K2.5):

```
model,registry,version,...,avg_accuracy,accuracy_coding,accuracy_general_knowledge,accuracy_qa,accuracy_reasoning,input_cost_per_1M_usd,output_cost_per_1M_usd,total_cost_per_1M_usd,quality_benchmark_cost_usd,total_benchmark_run_cost_usd,...,uses_reasoning
Kimi-K2.5,azureml-moonshotai,1,...,0.654934,0.526615,0.798246,0.65467,0.776152,0.6,3,1.2,110.79,113.55,...,false
```

`sample.json` is a trimmed excerpt of the live feed, included so you can try the
script offline.
