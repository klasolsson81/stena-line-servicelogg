namespace Servicelogg.Api.Domain;

public static class Roles
{
    public const string Staff = "Personal";
    public const string ShiftLeader = "Skiftledare";
    public const string RouteManager = "Ruttansvarig";

    public static readonly string[] All = [Staff, ShiftLeader, RouteManager];
}
