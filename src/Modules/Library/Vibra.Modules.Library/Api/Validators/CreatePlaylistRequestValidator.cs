using Vibra.Modules.Library.Application.Contracts;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Api.Validators;

internal sealed class CreatePlaylistRequestValidator : IRequestValidator<CreatePlaylistRequest>
{
    public IReadOnlyList<FieldError> Validate(CreatePlaylistRequest request) => [.. InputRules.PlaylistName(request.Name)];
}
