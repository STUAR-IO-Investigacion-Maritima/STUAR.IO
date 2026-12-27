using Stuar.IO.Contracts.Rias;

namespace Stuar.IO.Api.Rias;

/// <summary>Catálogo estático de rías. Se sustituirá por la fuente de datos definitiva.</summary>
internal sealed class InMemoryRiaRepository : IRiaRepository
{
    private static readonly RiaDto[] Rias =
    [
        new("vigo", "Ría de Vigo", RiaZone.RiasBaixas, 42.24, -8.78),
        new("pontevedra", "Ría de Pontevedra", RiaZone.RiasBaixas, 42.38, -8.79),
        new("arousa", "Ría de Arousa", RiaZone.RiasBaixas, 42.53, -8.93),
        new("muros-noia", "Ría de Muros e Noia", RiaZone.RiasBaixas, 42.77, -9.02),
        new("corcubion", "Ría de Corcubión", RiaZone.CostaDaMorte, 42.93, -9.18),
        new("camarinas", "Ría de Camariñas", RiaZone.CostaDaMorte, 43.12, -9.17),
        new("corme-laxe", "Ría de Corme e Laxe", RiaZone.CostaDaMorte, 43.27, -8.97),
        new("coruna", "Ría da Coruña", RiaZone.GolfoArtabro, 43.36, -8.39),
        new("ares-betanzos", "Ría de Ares e Betanzos", RiaZone.GolfoArtabro, 43.40, -8.24),
        new("ferrol", "Ría de Ferrol", RiaZone.GolfoArtabro, 43.46, -8.25),
        new("cedeira", "Ría de Cedeira", RiaZone.RiasAltas, 43.66, -8.06),
        new("ortigueira", "Ría de Ortigueira", RiaZone.RiasAltas, 43.70, -7.85),
        new("barqueiro", "Ría do Barqueiro", RiaZone.RiasAltas, 43.75, -7.68),
        new("viveiro", "Ría de Viveiro", RiaZone.RiasAltas, 43.68, -7.59),
        new("ribadeo", "Ría de Ribadeo", RiaZone.RiasAltas, 43.53, -7.04),
    ];

    public IReadOnlyList<RiaDto> GetAll() => Rias;

    public RiaDto? GetById(string id) =>
        Rias.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase));
}
