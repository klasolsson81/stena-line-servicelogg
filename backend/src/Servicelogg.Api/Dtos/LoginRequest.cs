using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

// The password is never stored or searched for as text, only compared with its hash, so it may hold any character.
public sealed record LoginRequest([Required, NoControlCharacters] string Email, [Required] string Password)
{
    // MVC writes the action's arguments to the log on Trace, and a record's ToString would include the password. The
    // record is sealed, so that no record derived from it gets a ToString of its own.
    public override string ToString() => $"{nameof(LoginRequest)} {{ {nameof(Email)} = {Email} }}";
}
