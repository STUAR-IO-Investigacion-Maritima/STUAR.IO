using Stuar.IO.Contracts.Rias;

namespace Stuar.IO.Api.Rias;

public interface IRiaRepository
{
    IReadOnlyList<RiaDto> GetAll();

    RiaDto? GetById(string id);
}
