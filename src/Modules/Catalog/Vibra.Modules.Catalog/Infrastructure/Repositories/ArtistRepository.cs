using BindSharp;
using BindSharp.Extensions;
using Npgsql;
using Vibra.Modules.Catalog.Application.Errors;
using Vibra.Modules.Catalog.Application.Repositories;
using Vibra.Modules.Catalog.Domain;
using Vibra.Modules.Catalog.Infrastructure.Sql;
using Vibra.Shared.Domain;
using Vibra.Shared.Infrastructure;

namespace Vibra.Modules.Catalog.Infrastructure.Repositories;

internal sealed class ArtistRepository : BaseDatabaseService, IArtistRepository
{
    public ArtistRepository(NpgsqlDataSource dataSource)
        : base(dataSource)
    {
    }

    public Task<Result<IReadOnlyList<Artist>, RepositoryError>> ListAsync(
        PageRequest page, CancellationToken cancellationToken) =>
        PageAsync(
            ArtistRepositorySql.CursorExists,
            ArtistRepositorySql.List,
            new { page.After, Take = page.Limit + 1 },
            page.After,
            exception => new ListArtistsFailed(exception),
            cancellationToken);

    public Task<Result<IReadOnlyList<Artist>, RepositoryError>> ListFeaturedAsync(
        PageRequest page, CancellationToken cancellationToken) =>
        PageAsync(
            ArtistRepositorySql.FeaturedCursorExists,
            ArtistRepositorySql.ListFeatured,
            new { page.After, Take = page.Limit + 1 },
            page.After,
            exception => new ListFeaturedArtistsFailed(exception),
            cancellationToken);

    public Task<Result<IReadOnlyList<Artist>, RepositoryError>> SearchAsync(
        string query, PageRequest page, CancellationToken cancellationToken) =>
        PageAsync(
            ArtistRepositorySql.SearchCursorExists,
            ArtistRepositorySql.Search,
            new { Query = query, page.After, Take = page.Limit + 1 },
            page.After,
            exception => new SearchArtistsFailed(exception),
            cancellationToken);

    public Task<Result<Artist?, RepositoryError>> FindAsync(Guid artistCode, CancellationToken cancellationToken) =>
        TryDbAsync(
                () => QuerySingleOrDefaultAsync<ArtistRow>(
                    ArtistRepositorySql.Find, new { ArtistCode = artistCode }, cancellationToken),
                exception => (RepositoryError)new FindArtistFailed(exception),
                cancellationToken)
            .MapAsync(row => row?.ToArtist());

    private Task<Result<IReadOnlyList<Artist>, RepositoryError>> PageAsync(
        string cursorSql,
        string listSql,
        object parameters,
        Guid? after,
        Func<Exception, RepositoryError> errorFactory,
        CancellationToken cancellationToken) =>
        TryDbAsync(
                async () =>
                {
                    if (after is not null
                        && !await ExecuteScalarAsync<bool>(cursorSql, parameters, cancellationToken))
                        return null;

                    var rows = await QueryAsync<ArtistRow>(listSql, parameters, cancellationToken);

                    return (IReadOnlyList<Artist>?)[.. rows.Select(row => row.ToArtist())];
                },
                errorFactory,
                cancellationToken)
            .EnsureNotNullAsync(new UnknownCursor());
}
