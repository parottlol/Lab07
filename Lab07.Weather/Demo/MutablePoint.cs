namespace Lab07.Weather.Demo;

// Намеренное нарушение правила «структуры только readonly»: нужна для демонстрации ловушки.
internal struct MutablePoint
{
    public int X { get; set; }

    public int Y { get; set; }
}