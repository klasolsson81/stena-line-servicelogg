namespace Servicelogg.Api.Domain;

public static class ProblemLocation
{
    // The form that two locations are compared in: the spaces around the text and the case do not matter (KF-12).
    public static string Normalize(string location) => location.Trim().ToLowerInvariant();
}
