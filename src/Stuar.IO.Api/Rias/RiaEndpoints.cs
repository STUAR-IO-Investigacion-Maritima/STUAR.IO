using Microsoft.AspNetCore.Http.HttpResults;
using Stuar.IO.Contracts;
using Stuar.IO.Contracts.Rias;

namespace Stuar.IO.Api.Rias;

internal static class RiaEndpoints
{
    public static IEndpointRouteBuilder MapRiaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.Rias.Group).WithTags("Rías");

        group.MapGet("/", (IRiaRepository repository) => TypedResults.Ok(repository.GetAll()))
            .WithName("GetRias")
            .WithSummary("Lista las rías gallegas disponibles.");

        group.MapGet("/{id}", Results<Ok<RiaDto>, NotFound> (string id, IRiaRepository repository) =>
                repository.GetById(id) is { } ria ? TypedResults.Ok(ria) : TypedResults.NotFound())
            .WithName("GetRia")
            .WithSummary("Obtiene una ría por su identificador.");

        return app;
    }
}
