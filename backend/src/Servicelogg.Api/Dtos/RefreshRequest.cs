using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

// The refresh token comes in the body and not in a cookie. The browser never sends the body by itself, so another
// site cannot make it call refresh or logout (CSRF), and the API needs no CSRF token.
public sealed record RefreshRequest([Required] string RefreshToken)
{
    // MVC writes the action's arguments to the log on Trace, and a record's ToString would include the token.
    public override string ToString() => $"{nameof(RefreshRequest)} {{ }}";
}
