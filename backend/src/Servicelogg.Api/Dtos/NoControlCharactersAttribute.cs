using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

// The rule for every free text field in a request DTO, and the e-mail at login. A text area gives line breaks and a
// pasted text can have tabs, but no other control character is part of what someone writes. PostgreSQL refuses NUL in
// text, so without the rule it would be a 500 instead of a 400 (MB-6.1, MB-6.2). The archive's search text is stricter
// on purpose (ArchiveQuery.Q): a search text has no line breaks or tabs either.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NoControlCharactersAttribute()
    : ValidationAttribute("The field {0} must not contain control characters.")
{
    public override bool IsValid(object? value) => value is not string text || !text.Any(IsForbidden);

    private static bool IsForbidden(char character) =>
        char.IsControl(character) && character is not ('\n' or '\r' or '\t');
}
