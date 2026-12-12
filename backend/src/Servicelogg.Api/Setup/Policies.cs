namespace Servicelogg.Api.Setup;

// The role policies, one for each set of columns in the authorization matrix (docs/06). AuthorizationSetup says what
// each of them requires.
public static class Policies
{
    // Personal or Skiftledare on a ship or in a terminal: log a problem and, in US-1.3, correct one.
    public const string UnitStaff = nameof(UnitStaff);

    // Skiftledare on a ship or in a terminal: close a problem, write the handover note and assign a problem.
    public const string ShiftLeader = nameof(ShiftLeader);

    // Skiftledare on a ship: passenger messages, which belong to a departure (KF-7, KF-13).
    public const string ShipShiftLeader = nameof(ShipShiftLeader);

    // Ruttansvarig: the ships, the terminals, the recurring problems and the archive.
    public const string RouteManager = nameof(RouteManager);
}
