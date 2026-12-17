namespace Lab07.Weather.Model;

internal enum ParseError
{
    None = 0,
    EmptyLine,
    WrongFormat,
    InvalidDate,
    InvalidNumber,
    UnknownUnit,
    OutOfRange,
}