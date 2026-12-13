using Vibra.Modules.Library.Application.Contracts;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Library.Api.Validators;

internal sealed class AddPlaylistTrackRequestValidator : IRequestValidator<AddPlaylistTrackRequest>
{
    public IReadOnlyList<FieldError> Validate(AddPlaylistTrackRequest request) => [.. InputRules.TrackId(request.TrackId)];
}
