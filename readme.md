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
