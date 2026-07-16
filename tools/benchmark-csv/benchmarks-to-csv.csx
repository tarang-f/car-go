#nullable enable
// benchmarks-to-csv.csx
// ---------------------------------------------------------------------------
// Fetches the Azure AI Foundry model-benchmarks JSON and flattens it into a CSV
// of models with accuracy (per leaderboard), cost, latency and capability /
// "agent feature" columns (chat-completion, reasoning, coding, qa, ...).
//
// Run it with dotnet-script (https://github.com/dotnet-script/dotnet-script):
//     dotnet tool install -g dotnet-script
//     dotnet-script benchmarks-to-csv.csx                    # fetch live + write models.csv
//     dotnet-script benchmarks-to-csv.csx -- -o out.csv      # custom output path
//     dotnet-script benchmarks-to-csv.csx -- -i sample.json  # read a local file instead
//     dotnet-script benchmarks-to-csv.csx -- --long rows.csv # also emit one-row-per-benchmark
//
// No third-party packages required: only System.Net.Http + System.Text.Json.
// ---------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

const string DefaultUrl =
    "https://ai.azure.com/modelcache/benchmarks/en/prod/indexEntitiesResponse/benchmarks.json";

// ------------------------------- helpers -----------------------------------

// Safe child accessor: never throws on missing / non-object elements.
JsonElement Child(JsonElement e, string name)
{
    if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v)) return v;
    return default; // ValueKind == Undefined
}

// Read a string from a nested path; numbers/bools are stringified. null if absent.
string? Str(JsonElement e, params string[] path)
{
    var cur = e;
    foreach (var p in path)
    {
        if (cur.ValueKind != JsonValueKind.Object || !cur.TryGetProperty(p, out cur))
            return null;
    }
    return cur.ValueKind switch
    {
        JsonValueKind.String => cur.GetString(),
        JsonValueKind.Number => cur.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => null,
    };
}

// Read a number from a nested path (accepts numeric strings too). null if absent.
double? Num(JsonElement e, params string[] path)
{
    var cur = e;
    foreach (var p in path)
    {
        if (cur.ValueKind != JsonValueKind.Object || !cur.TryGetProperty(p, out cur))
            return null;
    }
    if (cur.ValueKind == JsonValueKind.Number && cur.TryGetDouble(out var d)) return d;
    if (cur.ValueKind == JsonValueKind.String &&
        double.TryParse(cur.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var ds))
        return ds;
    return null;
}

// CSV-escape a single field.
string Csv(string? s)
{
    s ??= "";
    if (s.IndexOfAny(new[] { '"', ',', '\n', '\r' }) >= 0)
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    return s;
}

// Format a nullable number for CSV (invariant, no trailing zeros). Empty if null.
string Fmt(double? d) =>
    d.HasValue ? d.Value.ToString("0.######", CultureInfo.InvariantCulture) : "";

void Fail(string msg)
{
    Console.Error.WriteLine("error: " + msg);
    Environment.Exit(1);
}

// Per-model rollup.
class ModelAgg
{
    public string Name = "";
    public string Registry = "";
    public string Version = "";
    public string AssetId = "";
    public SortedSet<string> Tasks = new(StringComparer.OrdinalIgnoreCase);
    public SortedSet<string> Leaderboards = new(StringComparer.OrdinalIgnoreCase);
    public SortedSet<string> EvalTypes = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, List<double>> AccByLeaderboard = new(StringComparer.OrdinalIgnoreCase);
    public List<double> AllAccuracy = new();
    public double TotalRunCostUsd;
    public double TotalInputTokens;
    public double TotalOutputTokens;
    public double TotalReasoningTokens;
    public int BenchmarkCount;
    // Pricing (from the "text_cost" row).
    public double? InputCostPer1M;
    public double? OutputCostPer1M;
    public double? TotalCostPer1M;
    public double? QualityBenchmarkCost;
    // Any performance / latency metrics found (keyed by original metric name).
    public Dictionary<string, List<double>> PerfMetrics = new(StringComparer.OrdinalIgnoreCase);

    public double? AvgAccuracy => AllAccuracy.Count > 0 ? AllAccuracy.Average() : (double?)null;
}

double Avg(List<double> xs) => xs.Count > 0 ? xs.Average() : 0.0;

// ------------------------------ arg parsing --------------------------------

string input = DefaultUrl;
string output = "models.csv";
string? longOutput = null;

var argv = (IReadOnlyList<string>)Args;
for (int i = 0; i < argv.Count; i++)
{
    var a = argv[i];
    string Value()
    {
        if (i + 1 >= argv.Count) { Fail($"option {a} needs a value"); }
        return argv[++i];
    }
    switch (a)
    {
        case "-h":
        case "--help":
            Console.WriteLine(
                "Usage: dotnet-script benchmarks-to-csv.csx -- [options]\n" +
                "  -i, --input <url|file>   Source JSON (default: Azure Foundry benchmarks URL)\n" +
                "  -o, --output <file>      Per-model CSV output (default: models.csv)\n" +
                "      --long <file>        Also write one-row-per-benchmark CSV\n" +
                "  -h, --help               Show this help");
            Environment.Exit(0);
            break;
        case "-i":
        case "--input":
            input = Value();
            break;
        case "-o":
        case "--output":
            output = Value();
            break;
        case "--long":
            longOutput = Value();
            break;
        default:
            if (!a.StartsWith("-")) input = a; // bare positional == input
            else Fail($"unknown option: {a}");
            break;
    }
}

// ------------------------------- load JSON ---------------------------------

string json;
if (input.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
    input.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine($"Downloading {input} ...");
    try
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        http.DefaultRequestHeaders.Add("User-Agent", "benchmarks-to-csv/1.0");
        http.DefaultRequestHeaders.Add("Accept", "application/json");
        json = await http.GetStringAsync(input);
    }
    catch (Exception ex)
    {
        Fail($"download failed: {ex.Message}");
        return; // unreachable; keeps the compiler happy about `json`
    }
}
else
{
    if (!File.Exists(input)) Fail($"input file not found: {input}");
    json = await File.ReadAllTextAsync(input);
}

JsonDocument doc;
try { doc = JsonDocument.Parse(json); }
catch (Exception ex) { Fail($"invalid JSON: {ex.Message}"); return; }

// Locate the entity array: root may be the array itself or wrap it under a key.
JsonElement value = default;
bool found = false;
var root = doc.RootElement;
if (root.ValueKind == JsonValueKind.Array) { value = root; found = true; }
else if (root.ValueKind == JsonValueKind.Object)
{
    foreach (var k in new[] { "value", "indexEntities", "entities", "results", "data" })
    {
        if (root.TryGetProperty(k, out value) && value.ValueKind == JsonValueKind.Array) { found = true; break; }
    }
}
if (!found) Fail("could not find the entity array (expected a top-level `value` array).");

// ------------------------------ aggregate ----------------------------------

var models = new Dictionary<string, ModelAgg>();
var longRows = new List<string[]>();
string[] longHeader =
{
    "model", "registry", "version", "evaluation_type", "task",
    "dataset_leaderboard", "dataset_category", "dataset_family", "dataset_name",
    "accuracy", "benchmark_run_cost_usd",
    "total_input_tokens", "total_output_tokens", "total_reasoning_tokens",
    "input_token_cost_per_1M_tokens", "output_token_cost_per_1M_tokens",
    "total_cost_per_1M_tokens", "quality_benchmark_cost", "n_shot",
};

foreach (var entity in value.EnumerateArray())
{
    if (entity.ValueKind != JsonValueKind.Object) continue;

    var ann = Child(entity, "annotations");
    var tags = Child(ann, "tags");
    var spec = Child(ann, "assetSpec");
    var metrics = Child(spec, "metrics");
    var props = Child(Child(entity, "properties"), "properties");

    string? modelName = Str(tags, "azure_model_name") ?? Str(spec, "modelName");
    if (string.IsNullOrEmpty(modelName)) continue;

    string version = Str(tags, "azure_latest_model_version") ?? Str(spec, "modelVersion") ?? "";
    string key = modelName + " " + version;

    if (!models.TryGetValue(key, out var m))
    {
        m = new ModelAgg { Name = modelName, Version = version };
        models[key] = m;
    }
    m.Registry = Str(tags, "azure_registry_name") ?? m.Registry;
    m.AssetId = Str(tags, "azure_latest_model_asset_id") ?? Str(spec, "modelAssetId") ?? m.AssetId;

    string? evalType = Str(tags, "evaluation_type");
    string? task = Str(tags, "task");
    string? leaderboard = Str(tags, "dataset_leaderboard");
    if (!string.IsNullOrEmpty(evalType)) m.EvalTypes.Add(evalType);
    if (!string.IsNullOrEmpty(task)) m.Tasks.Add(task);

    // Pricing fields (present on the text_cost row); take the first seen.
    m.InputCostPer1M ??= Num(metrics, "input_token_cost_per_1M_tokens");
    m.OutputCostPer1M ??= Num(metrics, "output_token_cost_per_1M_tokens");
    m.TotalCostPer1M ??= Num(metrics, "total_cost_per_1M_tokens");
    m.QualityBenchmarkCost ??= Num(metrics, "quality_benchmark_cost");

    // Accuracy (generation rows).
    var accuracy = Num(metrics, "accuracy");
    if (accuracy.HasValue)
    {
        m.AllAccuracy.Add(accuracy.Value);
        m.BenchmarkCount++;
        var lb = string.IsNullOrEmpty(leaderboard) ? "uncategorized" : leaderboard!;
        if (!m.AccByLeaderboard.TryGetValue(lb, out var list)) m.AccByLeaderboard[lb] = list = new();
        list.Add(accuracy.Value);
        m.Leaderboards.Add(lb);
    }

    // Token / run-cost sums.
    m.TotalRunCostUsd += Num(metrics, "benchmark_run_cost_usd") ?? 0;
    m.TotalInputTokens += Num(metrics, "total_input_tokens") ?? 0;
    m.TotalOutputTokens += Num(metrics, "total_output_tokens") ?? 0;
    m.TotalReasoningTokens += Num(metrics, "total_reasoning_tokens") ?? 0;

    // Latency / performance: capture any numeric metric that looks like a perf
    // measure, plus every numeric metric on a performance/latency eval row.
    bool perfRow = evalType != null &&
        (evalType.Contains("performance", StringComparison.OrdinalIgnoreCase) ||
         evalType.Contains("latency", StringComparison.OrdinalIgnoreCase) ||
         evalType.Contains("throughput", StringComparison.OrdinalIgnoreCase));
    if (metrics.ValueKind == JsonValueKind.Object)
    {
        foreach (var mp in metrics.EnumerateObject())
        {
            var nl = mp.Name.ToLowerInvariant();
            bool looksPerf = nl.Contains("latency") || nl.Contains("throughput") ||
                             nl.Contains("tokens_per") || nl.Contains("time_to") || nl.Contains("_tps");
            if ((perfRow || looksPerf) &&
                mp.Value.ValueKind == JsonValueKind.Number && mp.Value.TryGetDouble(out var pv))
            {
                if (!m.PerfMetrics.TryGetValue(mp.Name, out var pl)) m.PerfMetrics[mp.Name] = pl = new();
                pl.Add(pv);
            }
        }
    }

    // Long / detailed row.
    if (longOutput != null)
    {
        longRows.Add(new[]
        {
            modelName,
            m.Registry,
            version,
            evalType ?? "",
            task ?? "",
            leaderboard ?? "",
            Str(tags, "dataset_category") ?? "",
            Str(spec, "datasetFamily") ?? "",
            Str(spec, "datasetName") ?? "",
            Fmt(accuracy),
            Fmt(Num(metrics, "benchmark_run_cost_usd")),
            Fmt(Num(metrics, "total_input_tokens")),
            Fmt(Num(metrics, "total_output_tokens")),
            Fmt(Num(metrics, "total_reasoning_tokens")),
            Fmt(Num(metrics, "input_token_cost_per_1M_tokens")),
            Fmt(Num(metrics, "output_token_cost_per_1M_tokens")),
            Fmt(Num(metrics, "total_cost_per_1M_tokens")),
            Fmt(Num(metrics, "quality_benchmark_cost")),
            Str(props, "n_shot") ?? "",
        });
    }
}

if (models.Count == 0) Fail("no model entities found in the JSON.");

// -------------------------- build per-model CSV ----------------------------

// Dynamic column sets discovered across all models.
var allLeaderboards = models.Values
    .SelectMany(m => m.AccByLeaderboard.Keys)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
    .ToList();
var allPerf = models.Values
    .SelectMany(m => m.PerfMetrics.Keys)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
    .ToList();

var header = new List<string>
{
    "model", "registry", "version", "model_asset_id",
    "tasks", "leaderboards", "num_benchmarks", "avg_accuracy",
};
header.AddRange(allLeaderboards.Select(lb => "accuracy_" + lb));
header.AddRange(new[]
{
    "input_cost_per_1M_usd", "output_cost_per_1M_usd", "total_cost_per_1M_usd",
    "quality_benchmark_cost_usd", "total_benchmark_run_cost_usd",
    "total_input_tokens", "total_output_tokens", "total_reasoning_tokens", "uses_reasoning",
});
header.AddRange(allPerf.Select(p => "latency_" + p));

// Order rows as a leaderboard: models with accuracy first, best first.
var ordered = models.Values
    .OrderByDescending(m => m.AvgAccuracy.HasValue)
    .ThenByDescending(m => m.AvgAccuracy ?? 0)
    .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
    .ToList();

var sb = new StringBuilder();
sb.AppendLine(string.Join(",", header.Select(Csv)));
foreach (var m in ordered)
{
    var row = new List<string>
    {
        Csv(m.Name),
        Csv(m.Registry),
        Csv(m.Version),
        Csv(m.AssetId),
        Csv(string.Join(";", m.Tasks)),
        Csv(string.Join(";", m.Leaderboards)),
        m.BenchmarkCount.ToString(CultureInfo.InvariantCulture),
        Fmt(m.AvgAccuracy),
    };
    foreach (var lb in allLeaderboards)
        row.Add(m.AccByLeaderboard.TryGetValue(lb, out var xs) ? Fmt(Avg(xs)) : "");
    row.Add(Fmt(m.InputCostPer1M));
    row.Add(Fmt(m.OutputCostPer1M));
    row.Add(Fmt(m.TotalCostPer1M));
    row.Add(Fmt(m.QualityBenchmarkCost));
    row.Add(Fmt(m.TotalRunCostUsd));
    row.Add(Fmt(m.TotalInputTokens));
    row.Add(Fmt(m.TotalOutputTokens));
    row.Add(Fmt(m.TotalReasoningTokens));
    row.Add(m.TotalReasoningTokens > 0 ? "true" : "false");
    foreach (var p in allPerf)
        row.Add(m.PerfMetrics.TryGetValue(p, out var xs) ? Fmt(Avg(xs)) : "");
    sb.AppendLine(string.Join(",", row));
}

File.WriteAllText(output, sb.ToString(), new UTF8Encoding(false));

// ----------------------------- long CSV ------------------------------------

if (longOutput != null)
{
    var lsb = new StringBuilder();
    lsb.AppendLine(string.Join(",", longHeader.Select(Csv)));
    foreach (var r in longRows)
        lsb.AppendLine(string.Join(",", r.Select(Csv)));
    File.WriteAllText(longOutput, lsb.ToString(), new UTF8Encoding(false));
}

// ------------------------------- summary -----------------------------------

Console.Error.WriteLine(
    $"Wrote {ordered.Count} model(s) x {header.Count} column(s) -> {output}");
if (allPerf.Count == 0)
    Console.Error.WriteLine(
        "note: no latency/performance metrics were present in this data " +
        "(only accuracy + cost rows); latency columns were omitted.");
if (longOutput != null)
    Console.Error.WriteLine($"Wrote {longRows.Count} benchmark row(s) -> {longOutput}");
