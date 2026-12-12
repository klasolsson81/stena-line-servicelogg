namespace Servicelogg.Api.Domain;

// When the shift that a problem was logged in has ended (KF-11). On a ship a shift is a departure, so the shift lasts
// while the departure the problem was reported on is the ship's current departure. A terminal has no departures, and
// its shift is eight hours from the time the problem was created (KF-11; in the terminal an assumption). The hours are
// elapsed time in UTC, the same also on the night when summer time begins or ends.
// US-1.3 lets the creator correct the problem until then, and US-2.3 flags a high problem that is still open after it.
public static class ShiftRule
{
    public static readonly TimeSpan TerminalShift = TimeSpan.FromHours(8);

    // currentDepartureId is the ship's current departure at the time now, or null when it has none. A problem in a
    // terminal does not use it.
    public static bool HasEnded(Problem problem, int? currentDepartureId, DateTimeOffset now) =>
        problem.ShipId is null
            ? now - problem.CreatedAt >= TerminalShift
            : problem.ReportedDepartureId != currentDepartureId;

    // An open problem with High is flagged in V-2 once its shift has ended (US-2.3, KF-11, 1 dec 4).
    public static bool IsFlagged(Problem problem, int? currentDepartureId, DateTimeOffset now) =>
        problem is { Status: ProblemStatus.Open, Severity: ProblemSeverity.High }
        && HasEnded(problem, currentDepartureId, now);
}
