using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Identity.Application.Errors;
using Vibra.Modules.Identity.Application.Repositories;
using static Vibra.Modules.Identity.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Identity.Application.Services;

internal sealed class UserLookup : IUserLookup
{
    private readonly IUserRepository _users;

    public UserLookup(IUserRepository users)
    {
        _users = users;
    }

    public Task<Result<long, IdentityModuleError>> FindUserIdAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _users.FindByCodeAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .EnsureNotNullAsync(new IdentityModuleError.UserNotFound())
            .MapAsync(user => user.UserId);
}
