using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// The status of a problem in the archive: the two closed ones, so that Open is neither accepted nor offered in the
// message.
public sealed class ClosedStatusBinder : EnumNameBinder<ProblemStatus>
{
    protected override IReadOnlyList<ProblemStatus> Allowed { get; } =
        [ProblemStatus.Fixed, ProblemStatus.CannotBeFixedOnboard];
}
