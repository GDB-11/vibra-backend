using Vibra.Modules.History.Application.Contracts;
using Vibra.Shared.Api;
using Vibra.Shared.Domain;

namespace Vibra.Modules.History.Api.Validators;

internal sealed class RecordPlayRequestValidator : IRequestValidator<RecordPlayRequest>
{
    public IReadOnlyList<FieldError> Validate(RecordPlayRequest request) =>
    [
        .. InputRules.TrackId(request.TrackId),
        .. InputRules.PlayedMs(request.PlayedMs),
    ];
}
