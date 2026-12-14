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

string[] lines = File.ReadAllLines(
    GlobalConstants.FilePath,
    Encoding.UTF8
);

// Process data using LINQ
var results = lines
    .Select(line =>
    {
        var parts = line.Split(';');

        var stationName = parts[0];
        double temperature = double.Parse(parts[1]);

        return new
        {
            Station = stationName,
            Temperature = temperature
        };
    })
    .GroupBy(x => x.Station)
    .Select(g => new
    {
        Station = g.Key,
        Min = g.Min(x => x.Temperature),
        Mean = g.Average(x => x.Temperature),
        Max = g.Max(x => x.Temperature)
    })
    .OrderBy(o => o.Station)
    .ToList();

stopWatch.Stop();

// Format output
var output = "{" + string.Join(",",
                     results.Select(r =>
                         $"{r.Station}={r.Min:F1}/{r.Mean:F1}/{r.Max:F1}"))
                 + "}";

Console.WriteLine(output);
Console.WriteLine($"Processed {lines.Length:N0} rows");
Console.WriteLine($"Found {results.Count} unique Stations");
Console.WriteLine($"Elapsed: {stopWatch.Elapsed}");

// Save results to file
ResultLogger.SaveResult(
    projectName: "Level1_Naive",
    output: output,
    elapsed: stopWatch.Elapsed,
    rowCount: lines.Length,
    stationCount: results.Count
);