using Shared;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

Console.WriteLine("=========Level1 Naive LINQ implementation=============");
Console.WriteLine($"File: {GlobalConstants.FilePath}");
Console.WriteLine();

// Verify file exists
if (!File.Exists(GlobalConstants.FilePath))
{
    Console.WriteLine($"Error: File Not Found at {GlobalConstants.FilePath}");
    Console.WriteLine("Please create test file or update GlobalConstants.FilePath");
    return;
}

// Force Garbage Collection before measurement
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();

var stopWatch = Stopwatch.StartNew();

// HomeWork: Disk Sector Size, Disk CLuster Size, OS Page Size, Buffer Size
using var reader = new StreamReader(GlobalConstants.FilePath, Encoding.UTF8, true, bufferSize: 1024);

string line;
var lineCounter = 0;
var stations = new Dictionary<string, StationStats>(capacity: GlobalConstants.ExpectedStationCount);
while ((line = reader.ReadLine()) is not null)
{
    lineCounter++;

    var separatorIndex = line.IndexOf(';');
    var stationName = line[..separatorIndex];
    var temperature = double.Parse(line.AsSpan(start: separatorIndex + 1));

    if (!stations.TryGetValue(stationName, out var stat))
    {
        stat = new StationStats();
        stations.Add(stationName, stat);
    }

    stat.Update(temperature);
}

stopWatch.Stop();

// Format output
var sortedResults = stations.OrderBy(kvp => kvp.Key).ToList();
var output = ResultLogger.FormatOutput(sortedResults);

Console.WriteLine(output);
Console.WriteLine($"Processed {lineCounter:N0} rows");
Console.WriteLine($"Found {stations.Count} unique Stations");
Console.WriteLine($"Elapsed: {stopWatch.Elapsed}");

// Save results to file
ResultLogger.SaveResult(
    projectName: "Level2_Stream",
    output: output,
    elapsed: stopWatch.Elapsed,
    rowCount: lineCounter,
    stationCount: stations.Count
);
