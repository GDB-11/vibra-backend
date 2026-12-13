using Vibra.Modules.Library.Application.Contracts;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Api.Validators;

internal sealed class RenamePlaylistRequestValidator : IRequestValidator<RenamePlaylistRequest>
{
    public IReadOnlyList<FieldError> Validate(RenamePlaylistRequest request) => [.. InputRules.PlaylistName(request.Name)];
}
