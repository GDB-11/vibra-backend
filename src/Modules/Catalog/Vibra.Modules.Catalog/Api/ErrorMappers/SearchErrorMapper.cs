using Microsoft.AspNetCore.Mvc;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Catalog.Api.ErrorMappers;

internal sealed class SearchErrorMapper : ISearchErrorMapper
{
    public ProblemDetails Map(CatalogModuleError error) =>
        error switch
        {
            CatalogModuleError.InvalidCursor => Problems.Validation([new FieldError("cursor", error.Message)]),
            CatalogModuleError.UserNotFound => Problems.Unauthorized(),
            CatalogModuleError.DataAccess => Problems.Unexpected(),
            // Este controlador no los produce.
            CatalogModuleError.ArtistNotFound
                or CatalogModuleError.AlbumNotFound
                or CatalogModuleError.TrackNotFound => Problems.Unexpected(),
        };
}
