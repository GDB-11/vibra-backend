using Vibra.Modules.Library.Application.Contracts;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Api.Validators;

internal sealed class MovePlaylistTrackRequestValidator : IRequestValidator<MovePlaylistTrackRequest>
{
    public IReadOnlyList<FieldError> Validate(MovePlaylistTrackRequest request) => [.. InputRules.Position(request.Position)];
}
