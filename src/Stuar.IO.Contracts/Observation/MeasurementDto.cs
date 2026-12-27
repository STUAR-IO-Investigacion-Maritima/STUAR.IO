namespace Stuar.IO.Contracts.Observation;

/// <summary>Última medida válida de una variable en una plataforma.</summary>
/// <param name="Code">Código de parámetro de origen (TAU, SAL, VV…).</param>
/// <param name="Variable">Nombre genérico de la variable, usado al citar los datos.</param>
/// <param name="Title">Descripción completa de la medida, con su profundidad o altura.</param>
/// <param name="Decimals">Número de decimales con que la fuente publica el valor.</param>
public sealed record MeasurementDto(
    string Code,
    string Variable,
    string Title,
    MeasurementCategory Category,
    double Value,
    string Unit,
    int Decimals,
    DateTimeOffset TimeUtc);
