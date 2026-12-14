using Shared;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Text;

Console.WriteLine("=========Level4 MemoryMapped Stream implementation=============");
Console.WriteLine($"File: {GlobalConstants.FilePath}");
Console.WriteLine();

// Verify file exists
if (!File.Exists(GlobalConstants.FilePath))
{
    Console.WriteLine($"Error: File Not Found at {GlobalConstants.FilePath}");
    return;
}

// Force Garbage Collection before measurement
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();

var stopWatch = Stopwatch.StartNew();

var threadCount = Environment.ProcessorCount;

var threadLocalResults = new Dictionary<int, (string name, StationStatsStruct stats)>[threadCount];

var lineCounters = new long[threadCount];
using var fs = new FileStream(
    GlobalConstants.FilePath,
    FileMode.Open,
    FileAccess.Read);

long fileSize = fs.Length;

using var mmf = MemoryMappedFile.CreateFromFile(
    fs, null, 0,
    MemoryMappedFileAccess.Read,
    HandleInheritability.None,
    true);
using var accessor = mmf.CreateViewAccessor(0, fileSize, MemoryMappedFileAccess.Read);

unsafe
{
    byte* basePtr = null;

    accessor.SafeMemoryMappedViewHandle.AcquirePointer(ref basePtr);

    try
    {
        long dataStart = 0;

        if (fileSize >= 3 && basePtr[0] == 0xEF && basePtr[1] == 0xBB && basePtr[2] == 0xBF)
        {
            dataStart = 3;
        }

        var dataSize = fileSize - dataStart;
        var chunkSize = dataSize / threadCount;
        Parallel.For(0, threadCount, threadIndex =>
        {
            // calculate the chunk boundaries (relative to date start)
            var startPos = dataStart + (threadIndex * chunkSize);
            var endPos = (threadIndex == threadCount - 1) ? fileSize : dataStart + ((threadIndex + 1) * chunkSize);

            if (startPos > dataStart)
            {
                while (startPos > fileSize && basePtr[startPos -1] != '\n')
                {
                    startPos++;
                }
            }

            if (endPos < fileSize && threadIndex < threadCount - 1)
            {
                while (endPos < fileSize && basePtr[endPos - 1] != '\n')
                {
                    endPos++;
                }
            }

            var localStats = new Dictionary<int, (string name, StationStatsStruct stats)>();
            long localLineCount = 0;
            var pos = startPos;


            while (pos < endPos)
            {
                var semicolonPos = pos;
                while (semicolonPos < endPos && basePtr[semicolonPos] != '\n')
                {
                    semicolonPos++;
                }
                if (semicolonPos > endPos) break;

                // find the newline Pos

                var newLinePos = semicolonPos + 1;
                while (newLinePos < endPos && basePtr[newLinePos] != '\n')
                {
                    newLinePos++;
                }

                if (newLinePos > endPos && threadIndex < threadCount - 1) break;

                var nameSpan = new ReadOnlySpan<byte>(basePtr + pos, (int)(semicolonPos - pos));

                var hash = ComputeHash(nameSpan);

                // parse the temp Length

                var tempLen = (int)(newLinePos - semicolonPos -1);

                // Handle \r \n endings
                if(tempLen > 0 && newLinePos > 0 && basePtr[newLinePos -1] == '\r') {
                    tempLen--;
                }

                var tempSpan = new ReadOnlySpan<byte>(basePtr + semicolonPos + 1, tempLen);
                var temperature = ParseTemperature(tempSpan);

                if(localStats.TryGetValue(hash, out var entry)) {
                    entry.stats.Update(temperature);
                } else {
                    string name = Encoding.UTF8.GetString(nameSpan);
                    // new span
                    var stats = StationStatsStruct.Create();
                    stats.Update(temperature);
                    localStats[hash] = (name, stats);
                }
                localLineCount++;
                pos = newLinePos + 1;
            }
            threadLocalResults[threadIndex] = localStats;
            lineCounters[threadIndex] = localLineCount;
        });
    }
    finally
    {
        accessor.SafeMemoryMappedViewHandle.ReleasePointer();
    }

}


var finalResults = new Dictionary<string, StationStatsStruct>(GlobalConstants.ExpectedStationCount);
foreach(var localStats in threadLocalResults)
{
    if (localStats == null) continue;

    foreach(var (_, (name, stats)) in localStats)
    {
        if(finalResults.TryGetValue(name, out var existingStats))
        {
            existingStats.Merge(in stats);
            finalResults[name] = existingStats;
        } else {
            finalResults[name] = stats;
        }
    }
}
var totalLines = lineCounters.Sum();

// Format output
var sortedResults = finalResults
    .OrderBy(kvp => kvp.Key)
    .ToList();

var output = ResultLogger.FormatOutput(sortedResults);
Console.WriteLine(output);

Console.WriteLine();
Console.WriteLine($"Processed {totalLines:N0} rows");
Console.WriteLine($"Found {finalResults.Count:N0} unique Stations");
Console.WriteLine($"Elapsed: {stopWatch.Elapsed}");

// Save results to file
ResultLogger.SaveResult(
    projectName: "Level3_Parallel",
    output: output,
    elapsed: stopWatch.Elapsed,
    rowCount: totalLines,
    stationCount: finalResults.Count
);

// Memory info

Console.WriteLine();
Console.WriteLine("Memory Statistics");
Console.WriteLine($"Working Set: {Environment.WorkingSet / 1024 / 1024:N0} MB");
Console.WriteLine($" GC Total Memory : {GC.GetTotalMemory(false) / 1024 / 1024:N0} MB");
var gen0Collections = GC.CollectionCount(0);
var gen1Collections = GC.CollectionCount(1);
var gen2Collections = GC.CollectionCount(2);
Console.WriteLine($"Gen0 Collections: {gen0Collections}");
Console.WriteLine($"Gen1 Collections: {gen1Collections}");
Console.WriteLine($"Gen2 Collections: {gen2Collections}");

static double ParseTemperature(ReadOnlySpan<byte> span) {
    if(span.Length > 0 && span[^1] == '\r') {
        span = span[..^1];
    }

    var negative = false;
    var index = 0;

    // check for negative sign
    if (span[0] == '-')
    {
        negative = true;
        index = 1;
    }

    double result = 0;
    var decimalFound = false;
    var decimalPlace = 0.1;
    while(index < span.Length) {
        var c = span[index];
        if (c == '.') {
            decimalFound = true;
            int digit = c - '0';

            if(decimalFound) {
                result += digit * decimalPlace;
                decimalPlace *= 0.1;
            } else {
                result = (result * 10) + digit;
            }
        }
    }
    return negative? -result: result;
}

static int ComputeHash(ReadOnlySpan<byte> span)
{
    unchecked
    {
        var hash = unchecked((int)2166136261);
        foreach (var b in span)
        {
            hash   ^= b;
            hash *= 16777619;
        }
        return hash;
    }
}
