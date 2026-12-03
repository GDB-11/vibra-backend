using BindSharp;
using BindSharp.Extensions;
using Vibra.Modules.Identity.Application.Contracts;
using Vibra.Modules.Identity.Application.Errors;
using Vibra.Modules.Identity.Application.Repositories;
using static Vibra.Modules.Identity.Application.Errors.RepositoryErrorTranslation;

namespace Vibra.Modules.Identity.Application.Services;

internal sealed class UserProfileService : IUserProfileService
{
    private readonly IUserRepository _users;

    public UserProfileService(IUserRepository users)
    {
        _users = users;
    }

    public Task<Result<UserProfileResponse, IdentityModuleError>> GetCurrentAsync(
        Guid userCode, CancellationToken cancellationToken) =>
        _users.FindByCodeAsync(userCode, cancellationToken)
            .MapErrorAsync(ToModuleError)
            .EnsureNotNullAsync(new IdentityModuleError.UserNotFound())
            .MapAsync(user => new UserProfileResponse(user.UserCode, user.Email, user.DisplayName));
}
