namespace SortVisualizer.Api.Models;

public record TraceStep(int StepNumber, string Action, string Explanation,
                        int CodeLineNumber, object DataState);

public class TraceResponse
{
    public List<TraceStep> Steps { get; set; } = new();
    public string Code { get; set; } = "";
    public string AlgorithmTitle { get; set; } = "";
    public object? Result { get; set; }
}

// ---- внутренние ----
public record InternalSortRequest(string Algorithm, int[] Array);
public record Pointer(string Label, int Index);
public record RecursionFrame(int Lo, int Hi);

// новое — узел дерева рекурсии
public record TreeNode(
    int Id,
    int Lo,
    int Hi,
    int Depth,
    int ParentId,
    string State);   // "active" | "pending" | "done"

public record InternalState(
    string Type,
    int[] Array,
    int[] Ids,
    int[] Highlights,
    int[] Sorted,
    Pointer[] Pointers,
    int[]? ActiveRange,
    RecursionFrame[] Stack,
    TreeNode[]? Tree = null,
    int ActiveNodeId = -1
);

// ---- сортировка подсчётом ----
public record CountingState(
    string Type,
    int[] Array,
    int[] Ids,
    int[] Highlights,
    int[] Sorted,
    int[] Counts,
    int MinValue,
    int MaxValue,
    int ActiveCount,
    int[] Output,
    int[] OutputIds,
    string Phase
);

// ---- внешние ----
public record GenerateRequest(int Rows, int Columns);
public record ExternalSortRequest(string FileId, string Algorithm, int KeyIndex);
public record DiskFile(string Name, int[] Ids, int[][]? Runs = null, int[]? RunIndices = null);
public record MemoryBuffer(string Name, int[] Ids, int[][]? Runs = null, int[]? RunIndices = null);
public record ExternalState(string Type, string[] Columns, int KeyIndex, string[][] Rows,
                            DiskFile[] Disk, MemoryBuffer[] Memory, int[] Output, int[] Highlights,
                            int[][]? OutputRuns = null);

// ---- слова ----
public record WordSortRequest(string Text, string Algorithm);
public record WordBucket(char Key, int[] Ids);
public record WordState(
    string Type,
    string[] Words,
    int[] Ids,
    int[] Highlights,
    int Depth = 0,
    char? CurrentChar = null,
    WordBucket[]? Buckets = null,
    string? Phase = null,
    Pointer[]? Pointers = null
);
public record WordStat(string Word, int Count);