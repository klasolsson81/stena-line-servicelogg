namespace Servicelogg.Api.Domain;

// Stub so that the tests of US-1.3 compile.
public static class ShiftRule
{
    public static bool HasEnded(Problem problem, int? currentDepartureId, DateTimeOffset now) => false;
}
