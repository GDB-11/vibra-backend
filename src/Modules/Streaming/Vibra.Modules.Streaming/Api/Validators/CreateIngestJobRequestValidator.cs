using Vibra.Modules.Streaming.Application.Contracts;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.Streaming.Api.Validators;

internal sealed class CreateIngestJobRequestValidator : IRequestValidator<CreateIngestJobRequest>
{
    public IReadOnlyList<FieldError> Validate(CreateIngestJobRequest request) =>
        request.TrackId is { } trackId && trackId != Guid.Empty
            ? []
            : [new FieldError("trackId", "Indica la pista.")];
}
