
using Shared;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Text;

Console.WriteLine("========= Level 4 MemoryMapped Stream Implementation =========");
Console.WriteLine($"File: {GlobalConstants.FilePath}");
Console.WriteLine();

if (!File.Exists(GlobalConstants.FilePath))
{
    Console.WriteLine($"Error: File Not Found at {GlobalConstants.FilePath}");
    return;
}

// Force GC before measurement
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();

var stopwatch = Stopwatch.StartNew();

var threadCount = Environment.ProcessorCount;

var threadLocalResults =
    new Dictionary<int, (string name, StationStatsStruct stats)>[threadCount];

var lineCounters = new long[threadCount];

using var fs = new FileStream(
    GlobalConstants.FilePath,
    FileMode.Open,
    FileAccess.Read,
    FileShare.Read);

long fileSize = fs.Length;

using var mmf = MemoryMappedFile.CreateFromFile(
    fs,
    null,
    0,
    MemoryMappedFileAccess.Read,
    HandleInheritability.None,
    true);

using var accessor = mmf.CreateViewAccessor(
    0,
    fileSize,
    MemoryMappedFileAccess.Read);

unsafe
{
    byte* basePtr = null;

    accessor.SafeMemoryMappedViewHandle.AcquirePointer(ref basePtr);

    try
    {
        // Account for the accessor's view offset.
        basePtr += accessor.PointerOffset;

        long dataStart = 0;

        // Skip UTF-8 BOM
        if (fileSize >= 3 &&
            basePtr[0] == 0xEF &&
            basePtr[1] == 0xBB &&
            basePtr[2] == 0xBF)
        {
            dataStart = 3;
        }

        var dataSize = fileSize - dataStart;

        var chunkSize = dataSize / threadCount;

        Parallel.For(0, threadCount, threadIndex =>
        {
            long startPos = dataStart + threadIndex * chunkSize;

            long endPos = threadIndex == threadCount - 1
                ? fileSize
                : dataStart + (threadIndex + 1) * chunkSize;

            // Align start position to the beginning of a line.
            if (threadIndex > 0)
            {
                while (startPos < fileSize &&
                       basePtr[startPos - 1] != '\n')
                {
                    startPos++;
                }
            }

            // Extend end position to the end of a line.
            if (threadIndex < threadCount - 1)
            {
                while (endPos < fileSize &&
                       basePtr[endPos - 1] != '\n')
                {
                    endPos++;
                }
            }

            var localStats =
                new Dictionary<int, (string name, StationStatsStruct stats)>(
                    GlobalConstants.ExpectedStationCount);

            long localLineCount = 0;

            long pos = startPos;

            while (pos < endPos)
            {
                // Find semicolon separator.
                long semicolonPos = pos;

                while (semicolonPos < endPos &&
                       basePtr[semicolonPos] != ';')
                {
                    semicolonPos++;
                }

                if (semicolonPos >= endPos)
                    break;

                // Find newline.
                long newLinePos = semicolonPos + 1;

                while (newLinePos < endPos &&
                       basePtr[newLinePos] != '\n')
                {
                    newLinePos++;
                }

                // Determine temperature length.
                int tempLen = (int)(
                    newLinePos - semicolonPos - 1);

                // Remove carriage return for CRLF.
                if (tempLen > 0 &&
                    basePtr[newLinePos - 1] == '\r')
                {
                    tempLen--;
                }

                var nameSpan = new ReadOnlySpan<byte>(
                    basePtr + pos,
                    (int)(semicolonPos - pos));

                var tempSpan = new ReadOnlySpan<byte>(
                    basePtr + semicolonPos + 1,
                    tempLen);

                // Calculate station hash.
                int hash = ComputeHash(nameSpan);

                // Parse temperature.
                double temperature = ParseTemperature(tempSpan);

                if (localStats.TryGetValue(hash, out var entry))
                {
                    // IMPORTANT:
                    // Verify actual station name to avoid hash collisions.
                    if (entry.name.AsSpan().SequenceEqual(
                        Encoding.UTF8.GetString(nameSpan)))
                    {
                        entry.stats.Update(temperature);
                        localStats[hash] = entry;
                    }
                    else
                    {
                        throw new InvalidOperationException(
                            "Station hash collision detected. " +
                            "Use a collision-safe dictionary key.");
                    }
                }
                else
                {
                    string name = Encoding.UTF8.GetString(nameSpan);

                    var stats = StationStatsStruct.Create();

                    stats.Update(temperature);

                    localStats[hash] = (name, stats);
                }

                localLineCount++;

                // Move to the next line.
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

// Merge results from all threads.
var finalResults =
    new Dictionary<string, StationStatsStruct>(
        GlobalConstants.ExpectedStationCount);

foreach (var localStats in threadLocalResults)
{
    if (localStats == null)
        continue;

    foreach (var (_, (name, stats)) in localStats)
    {
        if (finalResults.TryGetValue(name, out var existingStats))
        {
            existingStats.Merge(stats);
            finalResults[name] = existingStats;
        }
        else
        {
            finalResults[name] = stats;
        }
    }
}

var totalLines = lineCounters.Sum();

// Sort results.
var sortedResults = finalResults
    .OrderBy(kvp => kvp.Key)
    .ToList();

// Format output.
var output = ResultLogger.FormatOutput(sortedResults);

Console.WriteLine(output);

Console.WriteLine();
Console.WriteLine($"Processed {totalLines:N0} rows");
Console.WriteLine($"Found {finalResults.Count:N0} unique Stations");
Console.WriteLine($"Elapsed: {stopwatch.Elapsed}");

// Save results.
ResultLogger.SaveResult(
    projectName: "Level4_MemoryMapped",
    output: output,
    elapsed: stopwatch.Elapsed,
    rowCount: totalLines,
    stationCount: finalResults.Count);

// Memory statistics.
Console.WriteLine();
Console.WriteLine("Memory Statistics");

Console.WriteLine(
    $"Working Set: {Environment.WorkingSet / 1024 / 1024:N0} MB");

Console.WriteLine(
    $"GC Total Memory: {GC.GetTotalMemory(false) / 1024 / 1024:N0} MB");

Console.WriteLine(
    $"Gen0 Collections: {GC.CollectionCount(0)}");

Console.WriteLine(
    $"Gen1 Collections: {GC.CollectionCount(1)}");

Console.WriteLine(
    $"Gen2 Collections: {GC.CollectionCount(2)}");

// Temperature parser.
static double ParseTemperature(ReadOnlySpan<byte> span)
{
    if (span.IsEmpty)
        throw new FormatException("Empty temperature.");

    bool negative = false;

    int index = 0;

    if (span[index] == '-')
    {
        negative = true;
        index++;
    }

    int result = 0;
    int decimalMultiplier = 1;

    bool decimalFound = false;

    while (index < span.Length)
    {
        byte c = span[index++];

        if (c == '.')
        {
            if (decimalFound)
                throw new FormatException("Invalid temperature.");

            decimalFound = true;
            continue;
        }

        int digit = c - '0';

        if (digit < 0 || digit > 9)
            throw new FormatException("Invalid temperature.");

        result = result * 10 + digit;

        if (decimalFound)
            decimalMultiplier *= 10;
    }

    double temperature = (double)result / decimalMultiplier;

    return negative ? -temperature : temperature;
}

// FNV-1a hash.
static int ComputeHash(ReadOnlySpan<byte> span)
{
    unchecked
    {
        int hash = (int)2166136261;

        foreach (byte b in span)
        {
            hash ^= b;
            hash *= 16777619;
        }

        return hash;
    }
}
