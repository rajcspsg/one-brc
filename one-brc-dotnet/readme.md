create project and submodules using below commands

dotnet new sln -n  one-brc
cd one-brc
dotnet new classlib -n Shared
dotnet new classlib -n Benchmarks
dotnet new console -n  DataGenerator
dotnet add DataGenerator/DataGenerator.csproj reference Shared/Shared.csproj


<h1>Build and run data generator </h1>
dotnet build
dotnet run --project DataGenerator

dotnet new console -n  Level1_Naive

dotnet add Level1_Naive/Level1_Naive.csproj reference Shared/Shared.csproj
dotnet run --project Level1_Naive


dotnet add Level2_Stream/Level2_Stream.csproj reference Shared/Shared.csproj


```dotnet

static long[] ComputeChunkBoundaries(string filePath, int threadCount) {

  var fileInfo = new FileInfo(filePath);
  var fileSize = fileInfo.Length;

  var boundaries = new long[threadCount + 1];
  int bomSize = 0;
  Span<byte> bom = stackalloc byte[4];
  using (var bomStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
  {
    int bytesRead = bomStream.Read(bom);
    if(bytesRead >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == oxBF)
      bomSize = 3; // UTF-8 // UTF-8
    else if (bytesRead >= 2 && bom[0] == 0xFF && bom[1] == 0xFE)
      bomSize = 2; // UTF-16 LE
    else if (bytesRead >= 2 && bom[0] == 0xFE && bom[1] == 0xFF)
      bomSize = 2; // UTF-16 BE
    else if (bytesRead >= 4 && bom[0] == 0xFF && bom[1] == 0xFE && bom[2] == 0x00 && bom[3] == 0x00)
      bomSize = 4; // UTF-32 LE
  }

  boundaries[threadCount] = fileSize;
  boundaries[0] = bomSize;

  var dataSize = fileSize - bomSize;
  var chunkSize = dataSize / threadCount;

  using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

  for(int i = 1; i < threadCount; i++) {
    // Target the end byte position for each thread
    var targetPos = i * chunkSize;

    // seek to the target byte position
    stream.Seek(targetPos, SeekOrigin.Begin);

    int b;
    while((b = stream.ReadByte()) != -1) {
      if (b == '\n') 
      {
        boundaries[i] = stream.Position;
        break;
      }
    }
    boundaries[i] = fileSize;
  }
 }
```
