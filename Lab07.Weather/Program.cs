using System.Globalization;
using System.Text;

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