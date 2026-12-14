
using Shared;
using System.Diagnostics;
using System.Globalization;
using System.Text;

const long DefaultRowCount = 1_000_000_000;
const int BufferSize = 8_000_000;
const string DefaultOutputPath = GlobalConstants.FilePath;
const int ProgressInterval = 10_000_000;


(string Name, double MeanTemp)[] stations =
[
    ("Abha", 18.0),
    ("Abidjan", 26.0),
    ("Abu Dhabi", 27.0),
    ("Abuja", 25.0),
    ("Accra", 26.0),
    ("Addis Ababa", 16.0),
    ("Adelaide", 17.3),
    ("Agra", 26.0),
    ("Ahmedabad", 27.4),
    ("Akita", 11.9),
    ("Albuquerque", 14.5),
    ("Alexandria", 20.0),
    ("Algiers", 18.2),
    ("Alice Springs", 21.0),
    ("Almaty", 10.0),
    ("Amman", 18.0),
    ("Amsterdam", 10.2),
    ("Ankara", 12.0),
    ("Antananarivo", 18.0),
    ("Apia", 27.0),
    ("Arequipa", 14.0),
    ("Arusha", 20.0),
    ("Asheville", 13.0),
    ("Asmara", 16.0),
    ("Astana", 3.5),
    ("Athens", 19.0),
    ("Atlanta", 17.0),
    ("Auckland", 15.0),
    ("Austin", 20.0),
    ("Baghdad", 23.0),
    ("Baku", 15.0),
    ("Bamako", 28.0),
    ("Bandung", 23.0),
    ("Bangkok", 28.6),
    ("Bangui", 26.0),
    ("Banjul", 27.0),
    ("Barcelona", 16.0),
    ("Barranquilla", 28.0),
    ("Basel", 10.5),
    ("Beijing", 12.0),
    ("Beirut", 20.0),
    ("Belfast", 9.5),
    ("Belgrade", 12.5),
    ("Belize City", 26.0),
    ("Bengaluru", 23.0),
    ("Berlin", 10.0),
    ("Bern", 9.0),
    ("Bilbao", 14.0),
    ("Birmingham", 10.0),
    ("Bishkek", 11.0),
    ("Bissau", 27.0),
    ("Bogota", 14.0),
    ("Bordeaux", 14.0),
    ("Boston", 11.0),
    ("Brasilia", 21.0),
    ("Bratislava", 11.0),
    ("Brazzaville", 25.0),
    ("Brisbane", 21.0),
    ("Brussels", 10.5),
    ("Bucharest", 11.0),
    ("Budapest", 11.0),
    ("Buenos Aires", 18.0),
    ("Cairo", 22.0),
    ("Calgary", 4.0),
    ("Canberra", 13.0),
    ("Cape Town", 17.0),
    ("Caracas", 25.0),
    ("Casablanca", 18.0),
    ("Cayenne", 26.0),
    ("Chennai", 28.0),
    ("Chiang Mai", 25.0),
    ("Chicago", 10.0),
    ("Chisinau", 10.0),
    ("Chittagong", 26.0),
    ("Christchurch", 12.0),
    ("Cleveland", 10.0),
    ("Colombo", 27.0),
    ("Columbus", 11.0),
    ("Conakry", 27.0),
    ("Copenhagen", 8.5),
    ("Cordoba", 18.0),
    ("Cotonou", 27.0),
    ("Dakar", 25.0),
    ("Dallas", 19.0),
    ("Damascus", 17.0),
    ("Dar es Salaam", 26.0),
    ("Darwin", 27.0),
    ("Delhi", 25.0),
    ("Denver", 10.0),
    ("Detroit", 10.0),
    ("Dhaka", 25.0),
    ("Doha", 27.0),
    ("Dubai", 27.0),
    ("Dublin", 9.7),
    ("Durban", 21.0),
    ("Dushanbe", 14.0),
    ("Edinburgh", 9.0),
    ("Edmonton", 4.0),
    ("Erbil", 19.0),
    ("Florence", 15.0),
    ("Frankfurt", 10.0),
    ("Freetown", 27.0),
    ("Fukuoka", 17.0),
    ("Gaborone", 21.0),
    ("Geneva", 10.5),
    ("George Town", 27.0),
    ("Glasgow", 9.0),
    ("Guangzhou", 22.0),
    ("Guatemala City", 20.0),
    ("Guayaquil", 25.0),
    ("Hamburg", 9.0),
    ("Hanoi", 24.0),
    ("Harare", 18.0),
    ("Havana", 25.0),
    ("Helsinki", 5.0),
    ("Ho Chi Minh City", 27.0),
    ("Hong Kong", 23.0),
    ("Honolulu", 25.0),
    ("Houston", 21.0),
    ("Hyderabad", 26.0),
    ("Istanbul", 14.0),
    ("Jacksonville", 21.0),
    ("Jakarta", 27.0),
    ("Jeddah", 28.0),
    ("Jerusalem", 18.0),
    ("Johannesburg", 16.0),
    ("Kabul", 12.0),
    ("Kampala", 21.0),
    ("Karachi", 26.0),
    ("Kathmandu", 18.0),
    ("Khartoum", 29.0),
    ("Kigali", 20.0),
    ("Kingston", 27.0),
    ("Kinshasa", 25.0),
    ("Kolkata", 26.0),
    ("Kuala Lumpur", 27.0),
    ("Kuwait City", 26.0),
    ("Kyiv", 9.0),
    ("La Paz", 8.0),
    ("Lagos", 27.0),
    ("Lahore", 24.0),
    ("Las Vegas", 20.0),
    ("Lima", 19.0),
    ("Lisbon", 17.0),
    ("Ljubljana", 10.0),
    ("Lome", 27.0),
    ("London", 11.0),
    ("Los Angeles", 18.0),
    ("Luanda", 25.0),
    ("Lusaka", 20.0),
    ("Luxembourg", 9.0),
    ("Lyon", 12.0),
    ("Madrid", 15.0),
    ("Malaga", 18.0),
    ("Managua", 27.0),
    ("Manama", 27.0),
    ("Manila", 27.0),
    ("Maputo", 22.0),
    ("Marseille", 15.0),
    ("Maseru", 15.0),
    ("Melbourne", 15.0),
    ("Mexico City", 16.0),
    ("Miami", 25.0),
    ("Milan", 13.0),
    ("Minneapolis", 7.0),
    ("Minsk", 7.0),
    ("Mogadishu", 27.0),
    ("Monrovia", 26.0),
    ("Montevideo", 17.0),
    ("Montreal", 7.0),
    ("Moscow", 5.0),
    ("Mumbai", 27.0),
    ("Munich", 9.0),
    ("Muscat", 28.0),
    ("Nairobi", 18.0),
    ("Naples", 16.0),
    ("Nashville", 15.0),
    ("Nassau", 25.0),
    ("New Delhi", 25.0),
    ("New Orleans", 21.0),
    ("New York", 13.0),
    ("Niamey", 29.0),
    ("Nicosia", 19.0),
    ("Osaka", 16.0),
    ("Oslo", 5.7),
    ("Ottawa", 6.0),
    ("Ouagadougou", 28.0),
    ("Panama City", 27.0),
    ("Paris", 12.0),
    ("Perth", 18.0),
    ("Phnom Penh", 28.0),
    ("Phoenix", 24.0),
    ("Podgorica", 15.0),
    ("Port Louis", 24.0),
    ("Port Moresby", 26.0),
    ("Porto", 15.0),
    ("Prague", 9.0),
    ("Pretoria", 18.0),
    ("Providence", 10.0),
    ("Pune", 24.0),
    ("Quebec City", 4.0),
    ("Quito", 14.0),
    ("Rabat", 18.0),
    ("Reykjavik", 4.3),
    ("Riga", 7.0),
    ("Rio de Janeiro", 24.0),
    ("Riyadh", 26.0),
    ("Rome", 15.0),
    ("Rotterdam", 10.0),
    ("Saint Petersburg", 5.0),
    ("Salvador", 26.0),
    ("San Diego", 17.0),
    ("San Francisco", 14.0),
    ("San Jose", 20.0),
    ("San Juan", 26.0),
    ("San Salvador", 24.0),
    ("Santiago", 15.0),
    ("Santo Domingo", 26.0),
    ("Sao Paulo", 19.0),
    ("Sarajevo", 10.0),
    ("Seattle", 11.0),
    ("Seoul", 12.0),
    ("Shanghai", 16.0),
    ("Shenzhen", 23.0),
    ("Singapore", 27.0),
    ("Skopje", 12.0),
    ("Sofia", 10.0),
    ("Stockholm", 7.0),
    ("Suva", 25.0),
    ("Sydney", 18.0),
    ("Taipei", 23.0),
    ("Tallinn", 6.0),
    ("Tashkent", 14.0),
    ("Tbilisi", 13.0),
    ("Tegucigalpa", 21.0),
    ("Tehran", 17.0),
    ("Tel Aviv", 20.0),
    ("Thimphu", 15.0),
    ("Tirana", 15.0),
    ("Tokyo", 16.0),
    ("Toronto", 9.0),
    ("Tripoli", 20.0),
    ("Tunis", 19.0),
    ("Ulaanbaatar", 0.0),
    ("Vaduz", 10.0),
    ("Valencia", 18.0),
    ("Valletta", 19.0),
    ("Vancouver", 10.0),
    ("Venice", 13.0),
    ("Vienna", 10.0),
    ("Vientiane", 26.0),
    ("Vilnius", 7.0),
    ("Warsaw", 8.0),
    ("Washington", 14.0),
    ("Wellington", 13.0),
    ("Windhoek", 20.0),
    ("Winnipeg", 3.0),
    ("Yangon", 27.0),
    ("Yaounde", 23.0),
    ("Yerevan", 12.0),
    ("Zagreb", 11.0),
    ("Zanzibar", 26.0),
    ("Zurich", 9.0),
    ("A Coruna", 14.0),
    ("Aarhus", 8.5),
    ("Aguascalientes", 18.0),
    ("Akron", 10.0),
    ("Albany", 10.0),
    ("Almeria", 19.0),
    ("Anchorage", 3.0),
    ("Angers", 12.0),
    ("Anshan", 10.0),
    ("Antwerp", 11.0),
    ("Aracaju", 26.0),
    ("Asuncion", 23.0),
    ("Athlone", 9.0),
    ("Baguio", 19.0),
    ("Bakersfield", 18.0),
    ("Baltimore", 13.0),
    ("Bangalore", 23.0),
    ("Bari", 16.0),
    ("Bariloche", 8.0),
    ("Belem", 26.0),
    ("Belo Horizonte", 21.0),
    ("Bergen", 7.0),
    ("Bhopal", 25.0),
    ("Bordeaux-Merignac", 14.0),
    ("Bremen", 9.0),
    ("Buffalo", 9.0),
    ("Cairns", 24.0),
    ("Cali", 24.0),
    ("Cambridge", 10.0),
    ("Cannes", 15.0),
    ("Cardiff", 10.0),
    ("Cartagena", 28.0),
    ("Catania", 18.0),
    ("Cebu", 27.0),
    ("Chandigarh", 24.0),
    ("Changsha", 17.0),
    ("Chengdu", 16.0),
    ("Chongqing", 18.0),
    ("Cincinnati", 12.0),
    ("Coimbatore", 26.0),
    ("Curitiba", 17.0),
    ("Da Nang", 26.0),
    ("Davao", 27.0),
    ("Dijon", 11.0),
    ("Dresden", 9.0),
    ("Dunedin", 11.0),
    ("Entebbe", 21.0),
    ("Faisalabad", 24.0),
    ("Faro", 18.0),
    ("Fes", 18.0),
    ("Fortaleza", 27.0),
    ("Fuzhou", 20.0),
    ("Galway", 10.0),
    ("Genoa", 15.0),
    ("Gold Coast", 21.0),
    ("Gothenburg", 7.0),
    ("Granada", 15.0),
    ("Guadalajara", 20.0),
    ("Guernsey", 12.0),
    ("Hiroshima", 16.0),
    ("Hobart", 12.0),
    ("Innsbruck", 9.0),
    ("Iquitos", 27.0),
    ("Izmir", 18.0),
    ("Jabalpur", 25.0),
    ("Jilin", 5.0),
    ("Jinan", 14.0),
    ("Jodhpur", 26.0),
    ("Kagoshima", 18.0),
    ("Kanpur", 25.0),
    ("Kano", 26.0),
    ("Kansas City", 13.0),
    ("Kaohsiung", 25.0),
    ("Kazan", 5.0),
    ("Kerman", 16.0),
    ("Kochi", 27.0),
    ("Konya", 11.0),
    ("Krakow", 8.0),
    ("La Rochelle", 13.0),
    ("Lanzhou", 10.0),
    ("Leeds", 9.0),
    ("Leipzig", 9.0),
    ("Lille", 11.0),
    ("Liverpool", 10.0),
    ("Lodz", 8.0),
    ("Lyon-Bron", 12.0),
    ("Mackay", 23.0),
    ("Madurai", 28.0),
    ("Malmo", 8.0),
    ("Manchester", 10.0),
    ("Mandalay", 28.0),
    ("Marrakech", 20.0),
    ("Medan", 27.0),
    ("Messina", 18.0),
    ("Mombasa", 26.0),
    ("Nagoya", 15.0),
    ("Nagpur", 26.0),
    ("Nanjing", 15.0),
    ("Nantes", 12.0),
    ("Nanning", 22.0),
    ("Nara", 14.0),
    ("Newcastle", 10.0),
    ("Nice", 16.0),
    ("Nuremberg", 9.0),
    ("Odesa", 10.0),
    ("Oita", 16.0),
    ("Okayama", 15.0),
    ("Okinawa", 23.0),
    ("Oran", 18.0),
    ("Palermo", 18.0),
    ("Palma", 17.0),
    ("Patna", 26.0),
    ("Peshawar", 22.0),
    ("Pisa", 15.0),
    ("Pittsburgh", 10.0),
    ("Plovdiv", 12.0),
    ("Plymouth", 11.0),
    ("Ponta Delgada", 17.0),
    ("Port Elizabeth", 17.0),
    ("Porto Alegre", 19.0),
    ("Poznan", 8.0),
    ("Pune Airport", 24.0),
    ("Ranchi", 24.0),
    ("Recife", 26.0),
    ("Richmond", 14.0),
    ("Rostov-on-Don", 10.0),
    ("Salzburg", 9.0),
    ("Samarkand", 15.0),
    ("Sapporo", 8.0),
    ("Sarasota", 23.0),
    ("Sendai", 12.0),
    ("Seville", 19.0),
    ("Shenyang", 9.0),
    ("Sialkot", 24.0),
    ("Split", 16.0),
    ("Surabaya", 28.0),
    ("Surat", 27.0),
    ("Tabriz", 12.0),
    ("Tainan", 24.0),
    ("Takamatsu", 16.0),
    ("Tangier", 18.0),
    ("Tartu", 6.0),
    ("Tianjin", 13.0),
    ("Toledo", 15.0),
    ("Turin", 12.0),
    ("Udaipur", 25.0),
    ("Ufa", 3.0),
    ("Utrecht", 10.0),
    ("Varanasi", 26.0),
    ("Verona", 13.0),
    ("Vladivostok", 5.0),
    ("Wenzhou", 18.0),
    ("Wuhan", 17.0),
    ("Xi'an", 14.0),
    ("Xiamen", 21.0),
    ("Yantai", 12.0),
    ("Yokohama", 16.0),
    ("Zhengzhou", 15.0),
    ("Zibo", 14.0),
    ("Zwickau", 9.0)
];

Console.WriteLine("===================================================================");
Console.WriteLine(" One BRC Weather Data Generator (.NET)");
Console.WriteLine("===================================================================");

Console.Write($"Row Count [{DefaultRowCount:N0}]: ");
var rowInput = Console.ReadLine();

var rowCount = string.IsNullOrWhiteSpace(rowInput)
    ? DefaultRowCount
    : long.Parse(
        rowInput.Replace(".", "")
                .Replace(",", "")
                .Replace("-", ""),
        CultureInfo.InvariantCulture);

Console.Write($"Output File [{DefaultOutputPath}]: ");
var pathInput = Console.ReadLine();

var outputPath = string.IsNullOrWhiteSpace(pathInput)
    ? DefaultOutputPath
    : pathInput;

if (rowCount <= 0)
    throw new ArgumentOutOfRangeException(nameof(rowCount));

Console.WriteLine();
Console.WriteLine($"Row Count: {rowCount:N0}");
Console.WriteLine($"Output File: {outputPath}");
Console.WriteLine($"Station Count: {stations.Length}");

var directory = Path.GetDirectoryName(outputPath);

if (!string.IsNullOrEmpty(directory) &&
    !Directory.Exists(directory))
{
    Directory.CreateDirectory(directory);
}

var stopwatch = Stopwatch.StartNew();

long lastProgressRows = 0;

Console.WriteLine();
Console.WriteLine("Generating Data...");

var utf8NoBom = new UTF8Encoding(false);

using (var fileStream = new FileStream(
    outputPath,
    FileMode.Create,
    FileAccess.Write,
    FileShare.None,
    BufferSize,
    FileOptions.SequentialScan))
using (var writer = new StreamWriter(
    fileStream,
    utf8NoBom,
    BufferSize))
{
    writer.NewLine = "\n";

    var random = new Random();
    var stationCount = stations.Length;

    for (long row = 0; row < rowCount; row++)
    {
        var stationIndex = random.Next(stationCount);
        var (name, meanTemp) = stations[stationIndex];

        // Box-Muller Gaussian distribution
        var u1 = Math.Max(random.NextDouble(), double.Epsilon);
        var u2 = random.NextDouble();

        var gaussian =
            Math.Sqrt(-2.0 * Math.Log(u1)) *
            Math.Cos(2.0 * Math.PI * u2);

        var temperature = meanTemp + gaussian * 10.0;

        temperature = Math.Round(
            Math.Clamp(temperature, -99.9, 99.9),
            1);

        writer.Write(name);
        writer.Write(';');

        writer.WriteLine(
            temperature.ToString("F1", CultureInfo.InvariantCulture));

        var completedRows = row + 1;

        if (completedRows - lastProgressRows >= ProgressInterval)
        {
            lastProgressRows = completedRows;

            var elapsed = stopwatch.Elapsed.TotalSeconds;
            var rowsPerSecond = completedRows / elapsed;

            var percentage =
                (double)completedRows / rowCount * 100;

            var estimatedTotal =
                rowCount / rowsPerSecond;

            var remaining =
                Math.Max(0, estimatedTotal - elapsed);

            Console.Write(
                $"\rProgress: {percentage,6:F2}% | " +
                $"{completedRows:N0}/{rowCount:N0} | " +
                $"{rowsPerSecond / 1_000_000:F2} M rows/sec | " +
                $"ETA: {TimeSpan.FromSeconds(remaining):hh\\:mm\\:ss}");
        }
    }
}

stopwatch.Stop();

var fileInfo = new FileInfo(outputPath);

Console.WriteLine();
Console.WriteLine();
Console.WriteLine("Generation Complete");
Console.WriteLine();

Console.WriteLine($"Total Rows: {rowCount:N0}");
Console.WriteLine($"Time Elapsed: {stopwatch.Elapsed:hh\\:mm\\:ss\\.fff}");

Console.WriteLine(
    $"Rows/Second: {rowCount / stopwatch.Elapsed.TotalSeconds:N0}");

Console.WriteLine($"Output File: {outputPath}");

if (fileInfo.Exists)
{
    var sizeGB =
        fileInfo.Length / (1024.0 * 1024.0 * 1024.0);

    Console.WriteLine(
        $"File Size: {sizeGB:F2} GB ({fileInfo.Length:N0} bytes)");
}

Console.WriteLine();
