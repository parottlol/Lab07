namespace Lab07.Weather.Model;

internal readonly record struct Reading(DateOnly Date, Temperature Value);