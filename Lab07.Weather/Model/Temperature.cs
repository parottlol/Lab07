namespace Lab07.Weather.Model;

internal readonly record struct Temperature
{
    public const double AbsoluteZeroCelsius = -273.15;

    public Temperature(double celsius) => Celsius = celsius;

    public double Celsius
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, AbsoluteZeroCelsius);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, double.MaxValue);
            field = value;
        }
    }

    public double Fahrenheit => (Celsius * 1.8) + 32;

    public double Kelvin => Celsius - AbsoluteZeroCelsius;

    public static Temperature FromFahrenheit(double fahrenheit) => new(FahrenheitToCelsius(fahrenheit));

    public static Temperature FromKelvin(double kelvin) => new(KelvinToCelsius(kelvin));

    public static double FahrenheitToCelsius(double fahrenheit) => (fahrenheit - 32) / 1.8;

    public static double KelvinToCelsius(double kelvin) => kelvin + AbsoluteZeroCelsius;

    public static bool IsValidCelsius(double celsius) =>
        double.IsFinite(celsius) && celsius >= AbsoluteZeroCelsius;

    public Temperature WithDelta(double delta) => this with { Celsius = Celsius + delta };

    public void Deconstruct(out double celsius, out double fahrenheit) =>
        (celsius, fahrenheit) = (Celsius, Fahrenheit);
}