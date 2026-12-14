namespace Shared;

using System;
using System.IO;

public static class GlobalConstants
{
    public const string FilesDirectory = "./Files/";

    public const string FilePath = "./Files/measurements.txt";

    public const int ExpectedStationCount = 10_000;
}

public static class ResultLogger
{
    private const string ResultFileName = "results.log";

    public static void SaveResult(
        string projectName,
        string output,
        TimeSpan elapsed,
        long rowCount,
        int stationCount
    )
    {
        try
        {
            var solutionDirectory = GlobalConstants.FilesDirectory;

            // Ensure directory exists
            Directory.CreateDirectory(solutionDirectory);

            var filePath = Path.Combine(
                solutionDirectory,
                ResultFileName
            );

            var workingSetMB = Environment.WorkingSet / 1024.0 / 1024.0;
            var gcMemoryMB = GC.GetTotalMemory(false) / 1024.0 / 1024.0;

            var gen0Collections = GC.CollectionCount(0);
            var gen1Collections = GC.CollectionCount(1);
            var gen2Collections = GC.CollectionCount(2);

            // Calculate throughput
            var throughputMBps = rowCount > 0 && elapsed.TotalSeconds > 0
                ? (rowCount * 25.0 / 1024 / 1024) / elapsed.TotalSeconds
                : 0;

            var rowsPerSecond = elapsed.TotalSeconds > 0
                ? rowCount / elapsed.TotalSeconds
                : 0;

            var logEntry = $"""
            =============================================================================================================
                [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {projectName}
            =============================================================================================================

                Performance:

                    Rows: {rowCount:N0}
                    Stations: {stationCount:N0}
                    Elapsed: {elapsed}
                    Throughput: {rowsPerSecond:N0} rows/sec ({throughputMBps:F2} MB/sec)

                Memory:
                    Working Set: {workingSetMB:N0} MB
                    GC Memory: {gcMemoryMB:N0} MB
                    Gen0 Collections: {gen0Collections}
                    Gen1 Collections: {gen1Collections}
                    Gen2 Collections: {gen2Collections}

                Processor:
                    CPU cores: {Environment.ProcessorCount}

            =============================================================================================================

            {output}

            """;

            File.AppendAllText(
                filePath,
                logEntry,
                System.Text.Encoding.UTF8
            );

            Console.WriteLine($"\nResult Saved: {filePath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Result could not be saved: {ex.Message}");
        }
    }


    public static string FormatOutput<T>(
        IEnumerable<KeyValuePair<string, T>> sortedResults
    ) where T : notnull
    {
        return "{" + string.Join(", ",
            sortedResults.Select(kvp => $"{kvp.Key} = {kvp.Value}")
        ) + "}";
    }

}


public class StationStats {
    public double Min { get; set; }

    public double Max { get; set; }

    public double Sum { get; set; }

    public double Count { get; set; }

    public double Mean => Count > 0? Sum /Count: 0;

    public void Update(double temp) {
        if (temp < Min)
            Min = temp;
        if (temp > Max)
            Max = temp;

        Sum += temp;
        Count++;
    }

    public void Merge(StationStats other) {
        if (other.Min < Min)
            Min = other.Min;
        if (other.Max > Max)
            Max = other.Max;

        Sum += other.Sum;
        Count+= other.Count;
    }
    public override string ToString () =>
        $"{Min:F1} / {Mean:F1} / {Max:F1}";
}


public struct StationStatsStruct
{
    public double Min;
    public double Max;
    public double Sum;
    public long Count;


    public static StationStatsStruct Create() => new()
    {
        Min = double.MaxValue,
        Max = double.MinValue,
        Sum = 0,
        Count = 0
    };

    public readonly double Mean => Count > 0 ? Sum / Count : 0;
    
    public void Update(double temp)
    {
        if (Count == 0)
        {
            Min = temp;
            Max = temp;
        }
        else
        {
            if (temp < Min)
                Min = temp;

            if (temp > Max)
                Max = temp;
        }

        Sum += temp;
        Count++;
    }

    public void Merge(StationStatsStruct other)
    {
        if (other.Count == 0)
            return;

        if (Count == 0)
        {
            Min = other.Min;
            Max = other.Max;
        }
        else
        {
            if (other.Min < Min)
                Min = other.Min;

            if (other.Max > Max)
                Max = other.Max;
        }

        Sum += other.Sum;
        Count += other.Count;
    }

    public override string ToString() =>
        $"{Min:F1} / {Mean:F1} / {Max:F1}";
}