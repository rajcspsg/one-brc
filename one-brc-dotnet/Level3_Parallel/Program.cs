
using Shared;
using System.Diagnostics;
using System.Globalization;
using System.Text;

Console.WriteLine("=========Level2 Parallel Stream implementation=============");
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

var chunkBoundaries = ComputeChunkBoundaries(
    GlobalConstants.FilePath,
    threadCount
);

var threadLocalResults = new Dictionary<string, StationStats>[threadCount];
var lineCounters = new long[threadCount];

Parallel.For(0, threadCount, threadIndex =>
{
    var localLineCounter = 0L;

    var startByte = chunkBoundaries[threadIndex];
    var endByte = chunkBoundaries[threadIndex + 1];

    var chunkLengthLong = endByte - startByte;

    if (chunkLengthLong > int.MaxValue)
    {
        throw new InvalidOperationException(
            "Chunk exceeds maximum supported byte array size."
        );
    }

    var chunkLength = (int)chunkLengthLong;

    var localStats = new Dictionary<string, StationStats>(
        GlobalConstants.ExpectedStationCount
    );

    if (chunkLength == 0)
    {
        threadLocalResults[threadIndex] = localStats;
        lineCounters[threadIndex] = 0;
        return;
    }

    var buffer = new byte[chunkLength];

    using (var stream = new FileStream(
        GlobalConstants.FilePath,
        FileMode.Open,
        FileAccess.Read,
        FileShare.Read))
    {
        stream.Seek(startByte, SeekOrigin.Begin);
        stream.ReadExactly(buffer);
    }

    var chunkText = Encoding.UTF8.GetString(buffer);

    var lineStart = 0;

    for (var i = 0; i < chunkText.Length; i++)
    {
        if (chunkText[i] == '\n')
        {
            var lineEnd = i;

            if (lineEnd > lineStart && chunkText[lineEnd - 1] == '\r')
            {
                lineEnd--;
            }

            if (lineEnd > lineStart)
            {
                if (ProcessLine(
                    chunkText.AsSpan(lineStart, lineEnd - lineStart),
                    localStats))
                {
                    localLineCounter++;
                }
            }

            lineStart = i + 1;
        }
    }

    // Process the last line if the file doesn't end with '\n'
    if (lineStart < chunkText.Length)
    {
        var lineEnd = chunkText.Length;

        if (lineEnd > lineStart && chunkText[lineEnd - 1] == '\r')
        {
            lineEnd--;
        }

        if (lineEnd > lineStart)
        {
            if (ProcessLine(
                chunkText.AsSpan(lineStart, lineEnd - lineStart),
                localStats))
            {
                localLineCounter++;
            }
        }
    }

    threadLocalResults[threadIndex] = localStats;
    lineCounters[threadIndex] = localLineCounter;
});

// Merge dictionaries
var finalResults = new Dictionary<string, StationStats>(
    GlobalConstants.ExpectedStationCount
);

foreach (var localStats in threadLocalResults)
{
    if (localStats == null)
        continue;

    foreach (var (stationName, stats) in localStats)
    {
        if (!finalResults.TryGetValue(stationName, out var existingStats))
        {
            existingStats = new StationStats();
            finalResults[stationName] = existingStats;
        }

        existingStats.Merge(stats);
    }
}

var totalLines = lineCounters.Sum();

stopWatch.Stop();

// Format output
var sortedResults = finalResults
    .OrderBy(kvp => kvp.Key)
    .ToList();

var output = ResultLogger.FormatOutput(sortedResults);

Console.WriteLine(output);
Console.WriteLine($"Processed {totalLines:N0} rows");
Console.WriteLine($"Found {finalResults.Count:N0} unique Stations");
Console.WriteLine($"Elapsed: {stopWatch.Elapsed}");

// Save results
ResultLogger.SaveResult(
    projectName: "Level3_Parallel",
    output: output,
    elapsed: stopWatch.Elapsed,
    rowCount: totalLines,
    stationCount: finalResults.Count
);


// ==========================================
// Process individual line
// ==========================================

static bool ProcessLine(
    ReadOnlySpan<char> line,
    Dictionary<string, StationStats> stations)
{
    var separationIndex = line.IndexOf(';');

    if (separationIndex < 0)
        return false;

    var stationName = line[..separationIndex].ToString();

    var temperature = double.Parse(
        line[(separationIndex + 1)..],
        CultureInfo.InvariantCulture
    );

    if (!stations.TryGetValue(stationName, out var stat))
    {
        stat = new StationStats();
        stations.Add(stationName, stat);
    }

    stat.Update(temperature);

    return true;
}


// ==========================================
// Compute chunk boundaries
// ==========================================

static long[] ComputeChunkBoundaries(
    string filePath,
    int threadCount)
{
    var fileInfo = new FileInfo(filePath);
    var fileSize = fileInfo.Length;

    var boundaries = new long[threadCount + 1];

    int bomSize = 0;

    Span<byte> bom = stackalloc byte[4];

    using (var bomStream = new FileStream(
        filePath,
        FileMode.Open,
        FileAccess.Read,
        FileShare.Read))
    {
        var bytesRead = bomStream.Read(bom);

        if (bytesRead >= 3 &&
            bom[0] == 0xEF &&
            bom[1] == 0xBB &&
            bom[2] == 0xBF)
        {
            bomSize = 3;
        }
        else if (
            bytesRead >= 2 &&
            ((bom[0] == 0xFF && bom[1] == 0xFE) ||
             (bom[0] == 0xFE && bom[1] == 0xFF)))
        {
            throw new NotSupportedException(
                "Only UTF-8 encoded files are supported."
            );
        }
        else if (
            bytesRead >= 4 &&
            bom[0] == 0xFF &&
            bom[1] == 0xFE &&
            bom[2] == 0x00 &&
            bom[3] == 0x00)
        {
            throw new NotSupportedException(
                "Only UTF-8 encoded files are supported."
            );
        }
    }

    var dataSize = fileSize - bomSize;

    boundaries[0] = bomSize;
    boundaries[threadCount] = fileSize;

    if (dataSize <= 0)
        return boundaries;

    using var stream = new FileStream(
        filePath,
        FileMode.Open,
        FileAccess.Read,
        FileShare.Read
    );

    for (int i = 1; i < threadCount; i++)
    {
        // Calculate target byte position
        var targetPos = bomSize + (dataSize * i / threadCount);

        if (targetPos >= fileSize)
        {
            boundaries[i] = fileSize;
            continue;
        }

        // If target is already at the beginning of a line,
        // no adjustment is necessary.
        if (targetPos > bomSize)
        {
            stream.Seek(targetPos - 1, SeekOrigin.Begin);

            if (stream.ReadByte() == '\n')
            {
                boundaries[i] = targetPos;
                continue;
            }
        }

        // Otherwise, advance to the next newline.
        stream.Seek(targetPos, SeekOrigin.Begin);

        int b;
        var foundBoundary = false;

        while ((b = stream.ReadByte()) != -1)
        {
            if (b == '\n')
            {
                boundaries[i] = stream.Position;
                foundBoundary = true;
                break;
            }
        }

        // Important: do not overwrite a successfully found boundary.
        if (!foundBoundary)
        {
            boundaries[i] = fileSize;
        }
    }

    return boundaries;
}
