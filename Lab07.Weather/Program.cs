using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;

using Lab07.Weather.Demo;
using Lab07.Weather.Model;

Console.OutputEncoding = Encoding.UTF8;

CultureInfo inv = CultureInfo.InvariantCulture;


string[] lines =
[
    "2026-12-03;21.5;C",
    "",
    "2026-12-01;68;F",
    "2026-12-02;21.5",
    "2026-13-45;10;C",
    "2026-12-04;abc;C",
    "2026-12-05;15;X",
    "2026-12-06;-500;C",
    "2026-12-02;295.65;k",
];

Console.WriteLine("=== 1. Результат разбора ===");

Reading[] buffer = new Reading[lines.Length];
List<ParseError> errors = [];
(int Valid, int Invalid) counter = (0, 0);

for (int i = 0; i < lines.Length; i++)
{
    if (TryParseReading(lines[i], out Reading reading, out ParseError error))
    {
        buffer[counter.Valid++] = reading;
    }
    else
    {
        counter.Invalid++;
        errors.Add(error);
        Console.WriteLine(string.Create(inv, $"Строка {i + 1}: {error} (\"{lines[i]}\")"));
    }
}

Console.WriteLine(string.Create(inv, $"Принято: {counter.Valid}, отклонено: {counter.Invalid}"));


Console.WriteLine();
Console.WriteLine("=== 2. Отчёт по принятым показаниям ===");

Span<Reading> accepted = buffer.AsSpan(0, counter.Valid);
var (min, max, avg) = Analyze(accepted);
Console.WriteLine(string.Create(inv, $"Минимум: {min.Celsius:F2} °C"));
Console.WriteLine(string.Create(inv, $"Максимум: {max.Celsius:F2} °C"));
Console.WriteLine(string.Create(inv, $"Среднее: {avg:F2} °C"));

SortInPlace(accepted);

Console.WriteLine("Тренд между соседними показаниями:");
for (int i = 1; i < accepted.Length; i++)
{
    var (previous, current) = (accepted[i - 1], accepted[i]);
    Trend trend = Classify(previous.Value.Celsius, current.Value.Celsius);
    Console.WriteLine(string.Create(inv, $"  {previous.Date:yyyy-MM-dd} -> {current.Date:yyyy-MM-dd}: {trend}"));
}

Console.WriteLine("По дате:");
foreach (Reading item in accepted)
{
    if (item is (var date, (var celsius, var fahrenheit)))
    {
        Console.WriteLine(string.Create(inv, $"  {date:yyyy-MM-dd}  {celsius,7:F2} °C  {fahrenheit,7:F2} °F"));
    }
}


Console.WriteLine();
Console.WriteLine("=== 3.1. Изменяемая структура ===");

List<MutablePoint> list = [new() { X = 1, Y = 2 }];
MutablePoint copy = list[0];
copy.X = 5;
int xAfterCopyChange = list[0].X;
Console.WriteLine(string.Create(inv, $"copy.X = {copy.X}, list[0].X = {xAfterCopyChange}: изменилась только копия"));

// list[0].X = 5; // CS1612: индексатор List<T> возвращает копию, а не переменную

list[0] = list[0] with { X = 5 };
Console.WriteLine(string.Create(inv, $"После list[0] = list[0] with {{ X = 5 }}: list[0].X = {list[0].X}"));

Console.WriteLine();
Console.WriteLine("=== 3.2. JSON и кортеж ===");

string tupleJson = JsonSerializer.Serialize((Name: "Ann", Age: 30));
string anonymousJson = JsonSerializer.Serialize(new { Name = "Ann", Age = 30 });
string recordJson = JsonSerializer.Serialize(new Person("Ann", 30));
Console.WriteLine($"Кортеж:        {tupleJson}");
Console.WriteLine($"Анонимный тип: {anonymousJson}");
Console.WriteLine($"Record:        {recordJson}");

Console.WriteLine();
Console.WriteLine("=== 3.3. Аллокации ===");
#if DEBUG
Console.WriteLine("Внимание: сборка Debug. Для замера запускайте с -c Release.");
#endif

const int LineCount = 100_000;
string[] bulk = GenerateLines(LineCount);

_ = ParseAllNaive(bulk);
_ = ParseAllSpan(bulk);

long start = GC.GetAllocatedBytesForCurrentThread();
int naiveCount = ParseAllNaive(bulk);
long naiveBytes = GC.GetAllocatedBytesForCurrentThread() - start;

start = GC.GetAllocatedBytesForCurrentThread();
int spanCount = ParseAllSpan(bulk);
long spanBytes = GC.GetAllocatedBytesForCurrentThread() - start;

Console.WriteLine(string.Create(inv, $"Split: {naiveBytes,12:N0} байт ({(double)naiveBytes / LineCount:F1} на строку)"));
Console.WriteLine(string.Create(inv, $"Span:  {spanBytes,12:N0} байт ({(double)spanBytes / LineCount:F1} на строку)"));


Console.WriteLine();
Console.WriteLine("=== Бонус: generic math ===");

var ints = AnalyzeNumbers<int>([3, 1, 2]);
var decimals = AnalyzeNumbers<decimal>([1.5m, 2.5m]);
Console.WriteLine(string.Create(inv, $"int:     min {ints.Min}, max {ints.Max}, среднее {ints.Average:F2}"));
Console.WriteLine(string.Create(inv, $"decimal: min {decimals.Min}, max {decimals.Max}, среднее {decimals.Average:F2}"));


Console.WriteLine();
Console.WriteLine("=== Проверки ===");

(string Name, bool Passed)[] checks =
[
    ("принято 3 строки, отклонено 6", counter == (3, 6)),
    ("встретились все виды ошибок", errors.Distinct().Count() == Enum.GetValues<ParseError>().Length - 1),
    ("минимум, максимум и среднее", IsClose(min.Celsius, 20) && IsClose(max.Celsius, 22.5) && IsClose(avg, 64.0 / 3)),
    ("показания отсортированы по дате", IsSortedByDate(accepted)),
    ("запятая не принята за десятичный разделитель", ErrorOf("2026-12-03;21,5;C") == ParseError.InvalidNumber),
    ("лишнее поле отклонено", ErrorOf("2026-12-03;21.5;C;1") == ParseError.WrongFormat),
    ("NaN отклонён", ErrorOf("2026-12-03;NaN;C") == ParseError.InvalidNumber),
    ("абсолютный ноль принят в C, F и K", ErrorOf("2026-12-03;-273.15;C") == ParseError.None
        && ErrorOf("2026-12-03;-459.67;F") == ParseError.None
        && ErrorOf("2026-12-03;0;K") == ParseError.None),
    ("тренды", Classify(1, 2) == Trend.Rising && Classify(2, 1) == Trend.Falling && Classify(1, 1) == Trend.Steady),
    ("WithDelta возвращает новое значение", IsClose(min.WithDelta(1.5).Celsius, 21.5) && IsClose(min.Celsius, 20)),
    ("изменение копии не затронуло список", xAfterCopyChange == 1),
    ("кортеж сериализуется в {}", tupleJson == "{}" && anonymousJson == recordJson),
    ("оба парсера приняли все строки", naiveCount == LineCount && spanCount == LineCount),
    ("Span выделяет меньше памяти, чем Split", spanBytes < naiveBytes),
    ("generic-анализ", ints == (1, 3, 2.0) && decimals == (1.5m, 2.5m, 2.0)),
];

int failed = 0;
foreach (var (name, passed) in checks)
{
    Console.WriteLine($"[{(passed ? "OK" : "FAIL")}] {name}");
    failed += passed ? 0 : 1;
}

return failed == 0 ? 0 : 1;


static bool TryParseReading(ReadOnlySpan<char> line, out Reading reading, out ParseError error)
{
    reading = default;

    if (line.IsWhiteSpace())
    {
        error = ParseError.EmptyLine;
        return false;
    }

    int first = line.IndexOf(';');
    if (first < 0)
    {
        error = ParseError.WrongFormat;
        return false;
    }

    ReadOnlySpan<char> dateText = line[..first];
    ReadOnlySpan<char> rest = line[(first + 1)..];

    int second = rest.IndexOf(';');
    if (second < 0 || rest[(second + 1)..].Contains(';'))
    {
        error = ParseError.WrongFormat;
        return false;
    }

    ReadOnlySpan<char> numberText = rest[..second];
    ReadOnlySpan<char> unitText = rest[(second + 1)..].Trim();

    if (!DateOnly.TryParse(dateText, CultureInfo.InvariantCulture, out DateOnly date))
    {
        error = ParseError.InvalidDate;
        return false;
    }


    if (!double.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
        || !double.IsFinite(number))
    {
        error = ParseError.InvalidNumber;
        return false;
    }

    TemperatureUnit unit = unitText switch
    {
        ['C' or 'c'] => TemperatureUnit.Celsius,
        ['F' or 'f'] => TemperatureUnit.Fahrenheit,
        ['K' or 'k'] => TemperatureUnit.Kelvin,
        _ => TemperatureUnit.Unknown,
    };

    if (unit == TemperatureUnit.Unknown)
    {
        error = ParseError.UnknownUnit;
        return false;
    }

    double celsius = unit switch
    {
        TemperatureUnit.Fahrenheit => Temperature.FahrenheitToCelsius(number),
        TemperatureUnit.Kelvin => Temperature.KelvinToCelsius(number),
        _ => number,
    };

    if (!Temperature.IsValidCelsius(celsius))
    {
        error = ParseError.OutOfRange;
        return false;
    }

    reading = new Reading(date, new Temperature(celsius));
    error = ParseError.None;
    return true;
}

static (Temperature Min, Temperature Max, double Average) Analyze(ReadOnlySpan<Reading> readings)
{
    ArgumentOutOfRangeException.ThrowIfZero(readings.Length, nameof(readings));

    var (min, max) = (readings[0].Value, readings[0].Value);
    double sum = 0;

    foreach (Reading reading in readings)
    {
        Temperature value = reading.Value;
        min = value.Celsius < min.Celsius ? value : min;
        max = value.Celsius > max.Celsius ? value : max;
        sum += value.Celsius;
    }

    return (min, max, sum / readings.Length);
}

static Trend Classify(double previous, double current)
{
    const double Tolerance = 0.01;

    return (previous, current) switch
    {
        (var p, var c) when Math.Abs(c - p) < Tolerance => Trend.Steady,
        (var p, var c) when c > p => Trend.Rising,
        _ => Trend.Falling,
    };
}

static void SortInPlace(Span<Reading> readings)
{
    for (int i = 1; i < readings.Length; i++)
    {
        for (int j = i; j > 0 && readings[j].Date < readings[j - 1].Date; j--)
        {
            (readings[j - 1], readings[j]) = (readings[j], readings[j - 1]);
        }
    }
}

static (T Min, T Max, double Average) AnalyzeNumbers<T>(ReadOnlySpan<T> values)
    where T : INumber<T>
{
    ArgumentOutOfRangeException.ThrowIfZero(values.Length, nameof(values));

    var (min, max) = (values[0], values[0]);
    double sum = 0;

    foreach (T value in values)
    {
        min = T.Min(min, value);
        max = T.Max(max, value);
        sum += double.CreateChecked(value);
    }

    return (min, max, sum / values.Length);
}


static string[] GenerateLines(int count)
{
    DateOnly firstDate = new(2000, 1, 1);
    string[] result = new string[count];

    for (int i = 0; i < count; i++)
    {
        char unit = (i % 3) switch { 0 => 'C', 1 => 'F', _ => 'K' };
        result[i] = string.Create(
            CultureInfo.InvariantCulture,
            $"{firstDate.AddDays(i % 9000):yyyy-MM-dd};{(i % 400) / 10.0:F1};{unit}");
    }

    return result;
}

// Только baseline для сравнения, в основном разборе Split не используется
static bool TryParseNaive(string line, out Reading reading)
{
    reading = default;
    string[] parts = line.Split(';');

    if (parts.Length != 3
        || !DateOnly.TryParse(parts[0], CultureInfo.InvariantCulture, out DateOnly date)
        || !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
    {
        return false;
    }

    double celsius = parts[2] switch
    {
        "C" or "c" => number,
        "F" or "f" => Temperature.FahrenheitToCelsius(number),
        "K" or "k" => Temperature.KelvinToCelsius(number),
        _ => double.NaN,
    };

    if (!Temperature.IsValidCelsius(celsius))
    {
        return false;
    }

    reading = new Reading(date, new Temperature(celsius));
    return true;
}

static int ParseAllNaive(string[] source)
{
    int count = 0;
    foreach (string line in source)
    {
        count += TryParseNaive(line, out _) ? 1 : 0;
    }

    return count;
}

static int ParseAllSpan(string[] source)
{
    int count = 0;
    foreach (string line in source)
    {
        count += TryParseReading(line, out _, out _) ? 1 : 0;
    }

    return count;
}


static ParseError ErrorOf(string line)
{
    _ = TryParseReading(line, out _, out ParseError error);
    return error;
}

static bool IsClose(double left, double right) => Math.Abs(left - right) < 1e-9;

static bool IsSortedByDate(ReadOnlySpan<Reading> readings)
{
    for (int i = 1; i < readings.Length; i++)
    {
        if (readings[i].Date < readings[i - 1].Date)
        {
            return false;
        }
    }

    return true;
}