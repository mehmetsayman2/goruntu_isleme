namespace ImageProcessingApp.Studio;

// Arayüz (React) ile C# arasında gidip gelen JSON mesajlarının içerikleri.
// JSON'da alan adları camelCase yazılır (ör. AssignmentId → assignmentId).

/// <summary>APPLY_PIPELINE: çalıştırılacak ödev ve parametreleri.</summary>
public sealed class RunRequest
{
    public long RequestId { get; set; }

    /// <summary>"7-0" gibi hafta-sıra numarası. Boşsa açık resim olduğu gibi gösterilir.</summary>
    public string AssignmentId { get; set; }

    /// <summary>Ödevin sorduğu sayılar, sorulma sırasıyla. Eksik olanlar varsayılan değeri alır.</summary>
    public int[] Values { get; set; } = Array.Empty<int>();
}

public sealed record AssignmentInfo(string Id, string Name, string Description, bool Interactive);
public sealed record WeekInfo(int Number, string Title, List<AssignmentInfo> Assignments);
public sealed record CatalogPayload(List<WeekInfo> Weeks);

public sealed record SourcePayload(string FileName, int Width, int Height, string SampleId);

public sealed record ParameterInfo(string Label, int Value, int DefaultValue, int Min, int Max);
public sealed record ResultInfo(string Title, int Width, int Height, string Url);

/// <summary>PIPELINE_RESULT. Resimler JSON içinde değil, Url adresinden ayrıca istenir.</summary>
public sealed record RunPayload(
    bool Ok, long RequestId, string AssignmentId, double ElapsedMs, bool UsesInput,
    string OriginalUrl, List<ParameterInfo> Parameters, List<ResultInfo> Results, string Error = null);
