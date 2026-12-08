using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Seed;

public record SeedAccount(string Email, string DisplayName, string Role, Ship? Ship = null, Terminal? Terminal = null);

// Made-up people. The passwords are set in #41 with UserManager.
public static class SeedAccounts
{
    public const string MalinLind = "malin.lind@servicelogg.test";
    public const string SaraEk = "sara.ek@servicelogg.test";
    public const string HenrikBerg = "henrik.berg@servicelogg.test";
    public const string AndersVik = "anders.vik@servicelogg.test";
    public const string LenaStrand = "lena.strand@servicelogg.test";
    public const string PatrikHolm = "patrik.holm@servicelogg.test";
    public const string KarinSjo = "karin.sjo@servicelogg.test";
    public const string MetteLund = "mette.lund@servicelogg.test";
    public const string RasmusDahl = "rasmus.dahl@servicelogg.test";
    public const string EvaNyman = "eva.nyman@servicelogg.test";

    public static IReadOnlyList<SeedAccount> For(SeededUnits units) =>
    [
        new(MalinLind, "Malin Lind", Roles.Staff, Ship: units.Nordvind),
        new(SaraEk, "Sara Ek", Roles.Staff, Ship: units.Nordvind),
        new(HenrikBerg, "Henrik Berg", Roles.ShiftLeader, Ship: units.Nordvind),
        new(AndersVik, "Anders Vik", Roles.Staff, Ship: units.Sydvind),
        new(LenaStrand, "Lena Strand", Roles.ShiftLeader, Ship: units.Sydvind),
        new(PatrikHolm, "Patrik Holm", Roles.Staff, Terminal: units.Gothenburg),
        new(KarinSjo, "Karin Sjö", Roles.ShiftLeader, Terminal: units.Gothenburg),
        new(MetteLund, "Mette Lund", Roles.Staff, Terminal: units.Frederikshavn),
        new(RasmusDahl, "Rasmus Dahl", Roles.ShiftLeader, Terminal: units.Frederikshavn),
        new(EvaNyman, "Eva Nyman", Roles.RouteManager),
    ];
}
