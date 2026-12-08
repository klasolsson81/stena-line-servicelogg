using Servicelogg.Api.Domain;
using static Servicelogg.Api.Data.Seed.SeedAccounts;
using static Servicelogg.Api.Domain.ProblemCategory;
using static Servicelogg.Api.Domain.ProblemSeverity;
using static Servicelogg.Api.Domain.ProblemStatus;

namespace Servicelogg.Api.Data.Seed;

// Problems, handover notes and passenger messages, placed relative to the time of the first start. A problem on a
// ship belongs to the departure that was current when it was reported: the ship's first departure that had not
// arrived. The data shows the current departure, a High problem open for more than one shift, a clear top five
// and more than a year of archive.
public class DemoData
{
    private readonly DateTimeOffset now;
    private readonly Dictionary<string, AppUser> users;
    private readonly ILookup<int, Departure> departuresByShip;
    private readonly UnitStaffing nordvind;
    private readonly UnitStaffing sydvind;
    private readonly UnitStaffing gothenburg;
    private readonly UnitStaffing frederikshavn;

    public DemoData(
        DateTimeOffset now, SeededUnits units, Dictionary<string, AppUser> users, IEnumerable<Departure> departures)
    {
        this.now = now;
        this.users = users;
        departuresByShip = departures.OrderBy(d => d.DepartsAt).ToLookup(d => d.ShipId);
        nordvind = new UnitStaffing(units.Nordvind, null, HenrikBerg, [MalinLind, SaraEk]);
        sydvind = new UnitStaffing(units.Sydvind, null, LenaStrand, [AndersVik]);
        gothenburg = new UnitStaffing(null, units.Gothenburg, KarinSjo, [PatrikHolm]);
        frederikshavn = new UnitStaffing(null, units.Frederikshavn, RasmusDahl, [MetteLund]);
    }

    public IEnumerable<Problem> Problems() =>
        OpenProblems().Concat(LastThirtyDays()).Concat(ThirtyDaysBefore()).Concat(Archive()).Select(ToProblem);

    public IEnumerable<HandoverNote> HandoverNotes() =>
    [
        Note(nordvind, "Hytt 7312 går inte att låsa. Tekniker kontaktad.", Ago(days: 1, hours: 2)),
        Note(nordvind, "Tekniker bokad till hamnuppehållet kl. 14:00. Hytt 7312 är fortfarande ur funktion.",
            CurrentShiftStart(nordvind) - TimeSpan.FromMinutes(15)),
        Note(sydvind, "Kortterminalen i butiken på däck 7 startar om. Felanmäld till tekniker.",
            CurrentShiftStart(sydvind) - TimeSpan.FromMinutes(10)),
        Note(gothenburg,
            "Skylten vid incheckningen visar fel avgång. Hänvisa passagerarna muntligt tills den är lagad.",
            Ago(hours: 7)),
    ];

    public IEnumerable<PassengerMessage> PassengerMessages() =>
    [
        Message(nordvind, "Restaurangen på däck 7 stänger 30 minuter tidigare i dag.",
            DuringCurrentShift(nordvind, 0.3)),
        Message(nordvind, "Wifi i loungen på däck 8 fungerar inte just nu.", DuringCurrentShift(nordvind, 0.75)),
        Message(nordvind, "Butiken öppnar 15 minuter senare.", DuringCurrentShift(nordvind, 0.1),
            hiddenAt: DuringCurrentShift(nordvind, 0.6)),
        Message(sydvind, "Kortbetalning i butiken på däck 7 kan krångla under resan.",
            DuringCurrentShift(sydvind, 0.5)),
    ];

    private IEnumerable<ProblemSeed> OpenProblems() =>
    [
        // On the current departure of M/S Nordvind (AK-1.1.1, AK-1.1.3, AK-1.4.1). Wifi is High but not flagged.
        new(nordvind, Cabin, "Hytt 412", Medium, "Trasig läslampa", DuringCurrentShift(nordvind, 0.2), MalinLind),
        new(nordvind, Cabin, "Hytt 402", Medium, "Kranen i badrummet droppar", DuringCurrentShift(nordvind, 0.4),
            SaraEk),
        new(nordvind, RestaurantAndShop, "Café däck 7", Low, "Passagerare påpekar att mjölken är slut",
            DuringCurrentShift(nordvind, 0.5), SaraEk),
        new(nordvind, TechnologyAndWifi, "Wifi däck 8", High, "Wifi nere i hela loungen",
            DuringCurrentShift(nordvind, 0.7), MalinLind),

        // Reported on earlier departures. Hytt 7312 is High and open for more than one shift (AK-2.3.1).
        new(nordvind, Cabin, "Hytt 7312", High, "Dörren går inte att låsa", Ago(days: 1, hours: 4), MalinLind,
            AssigneeName: "Tekniker – Jonas"),
        new(nordvind, SignageAndWayfinding, "Skylt däck 7", Low, "Skylten mot restaurangen pekar åt fel håll",
            Ago(days: 2, hours: 3), SaraEk),
        new(nordvind, Cleaning, "Toalett däck 6", Medium, "Golvbrunnen luktar", Ago(hours: 20), HenrikBerg),

        new(sydvind, Cabin, "Hytt 5120", Medium, "Elementet går inte att stänga av", DuringCurrentShift(sydvind, 0.3),
            AndersVik),
        new(sydvind, RestaurantAndShop, "Butik däck 7", High, "Kortterminalen startar om hela tiden",
            Ago(days: 1, hours: 2), AndersVik),

        // In a terminal a shift is 8 hours, so the High problem from 10 hours ago is flagged (AK-2.3.2).
        new(gothenburg, SignageAndWayfinding, "Incheckningen", High, "Skylten visar fel avgång", Ago(hours: 10),
            PatrikHolm),
        new(gothenburg, Cleaning, "Väntehallen", Low, "Papperskorgarna är fulla", Ago(hours: 1, minutes: 30),
            PatrikHolm),
        new(frederikshavn, TechnologyAndWifi, "Väntehallen", Medium, "Wifi kräver en inloggning som inte fungerar",
            Ago(hours: 3), MetteLund),
    ];

    // Together with the open problems, M/S Nordvind has seven combinations that occur at least twice in 30 days,
    // so the top five leaves two out, and M/S Sydvind has two (AK-3.1.1, AK-3.1.2). Wifi däck 8 and Café däck 7
    // have three each, and Wifi was reported last. Locations differ in case only (KF-12).
    private IEnumerable<ProblemSeed> LastThirtyDays() =>
    [
        Closed(nordvind, Cabin, "hytt 7312", High, "Dörren går inte att låsa", 3, Fixed, "Bytt batteri i låset"),
        Closed(nordvind, Cabin, "Hytt 7312", Medium, "Låset blinkar rött", 7, Fixed, "Återställt låset"),
        Closed(nordvind, Cabin, "Hytt 7312", High, "Dörren går inte att låsa", 12, CannotBeFixedOnboard,
            "Låset måste bytas i land"),
        Closed(nordvind, Cabin, "HYTT 7312", Medium, "Kortläsaren reagerar inte", 18, Fixed, "Rengjort kortläsaren"),
        Closed(nordvind, Cabin, "Hytt 7312", High, "Dörren går inte att låsa", 25, Fixed, "Bytt batteri i låset"),
        Closed(nordvind, SignageAndWayfinding, "Skylt däck 7", Low, "Skylten mot restaurangen pekar åt fel håll", 4,
            Fixed, "Vridit skylten rätt"),
        Closed(nordvind, SignageAndWayfinding, "Skylt däck 7", Low, "Skylten sitter löst", 9, Fixed, "Skruvat fast"),
        Closed(nordvind, SignageAndWayfinding, "skylt däck 7", Medium, "Skylten saknas", 15, CannotBeFixedOnboard,
            "Ny skylt beställd"),
        Closed(nordvind, SignageAndWayfinding, "Skylt däck 7", Low, "Skylten mot restaurangen pekar åt fel håll", 22,
            Fixed, "Vridit skylten rätt"),
        Closed(nordvind, Cabin, "Hytt 402", Medium, "Kranen i badrummet droppar", 5, Fixed, "Bytt packning"),
        Closed(nordvind, Cabin, "Hytt 402", Low, "Duschhandtaget sitter löst", 11, Fixed, "Dragit åt skruvarna"),
        Closed(nordvind, Cabin, "Hytt 402", Medium, "Kranen i badrummet droppar", 20, CannotBeFixedOnboard,
            "Blandaren måste bytas i land"),
        // 31 days ago, outside the 30-day window (AK-3.1.1).
        Closed(nordvind, Cabin, "Hytt 402", Medium, "Kranen i badrummet droppar", 31, Fixed, "Bytt packning"),
        Closed(nordvind, RestaurantAndShop, "Café däck 7", Low, "Kaffeautomaten är tom", 6, Fixed,
            "Fyllt på automaten"),
        Closed(nordvind, RestaurantAndShop, "Café däck 7", Medium, "Kassan fungerar inte", 14, Fixed,
            "Startat om kassan"),
        Closed(nordvind, TechnologyAndWifi, "Wifi däck 8", Medium, "Wifi är långsamt", 8, Fixed,
            "Startat om accesspunkten"),
        Closed(nordvind, TechnologyAndWifi, "Wifi däck 8", High, "Wifi nere i hela loungen", 19, Fixed,
            "Bytt accesspunkt"),
        Closed(nordvind, Cleaning, "Toalett däck 6", Low, "Pappret är slut", 13, Fixed, "Fyllt på"),
        // 10 days ago, found in the archive together with the one from 364 days ago (AK-3.2.1).
        Closed(nordvind, Other, "Bildäck", Low, "Lampa ur funktion vid trappan", 10, Fixed, "Bytt lysrör"),
        Closed(nordvind, Other, "Bildäck", Medium, "Dörren till trappan kärvar", 24, Fixed, "Smort gångjärnen"),
        Closed(nordvind, Cabin, "Hytt 8120", Low, "Gardinen har lossnat", 16, Fixed, "Hängt upp gardinen"),

        Closed(sydvind, Cabin, "Hytt 5120", Medium, "Elementet går inte att stänga av", 4, Fixed, "Bytt termostat"),
        Closed(sydvind, Cabin, "Hytt 5120", Low, "Elementet låter", 17, Fixed, "Luftat elementet"),
        Closed(sydvind, RestaurantAndShop, "Butik däck 7", Medium, "Kortterminalen startar om", 12, Fixed,
            "Bytt nätkabel"),
        Closed(sydvind, RestaurantAndShop, "Bar däck 8", Low, "Ismaskinen läcker", 9, Fixed, "Tömt och torkat"),
        Closed(sydvind, SignageAndWayfinding, "Trappa C", Low, "Däcksnumret saknas", 21, Fixed, "Satt upp ny skylt"),

        Closed(gothenburg, SignageAndWayfinding, "Incheckningen", Medium, "Skärmen är svart", 6, Fixed,
            "Startat om skärmen"),
        Closed(frederikshavn, Cleaning, "Toaletterna", Low, "Tvålen är slut", 11, Fixed, "Fyllt på"),
    ];

    // The 30 days before the last 30 days, so that M-2 can compare two periods. Hytt 7312 and Skylt däck 7 were
    // more common then, and Wifi däck 8 less common.
    private IEnumerable<ProblemSeed> ThirtyDaysBefore()
    {
        (ProblemCategory Category, string Location, string Description, string ClosingNote, int Count)[] combinations =
        [
            (Cabin, "Hytt 7312", "Dörren går inte att låsa", "Bytt batteri i låset", 9),
            (SignageAndWayfinding, "Skylt däck 7", "Skylten mot restaurangen pekar åt fel håll",
                "Vridit skylten rätt", 8),
            (RestaurantAndShop, "Café däck 7", "Kaffeautomaten är tom", "Fyllt på automaten", 4),
            (Cabin, "Hytt 402", "Kranen i badrummet droppar", "Bytt packning", 3),
            (TechnologyAndWifi, "Wifi däck 8", "Wifi är långsamt", "Startat om accesspunkten", 1),
        ];

        foreach (var combination in combinations)
        {
            for (var i = 0; i < combination.Count; i++)
            {
                var daysAgo = 32 + (i * 28 / combination.Count);
                yield return Closed(nordvind, combination.Category, combination.Location, Medium,
                    combination.Description, daysAgo, Fixed, combination.ClosingNote);
            }
        }
    }

    // Every third day from 395 to 61 days ago, on all four units, so the archive goes more than a year back.
    private IEnumerable<ProblemSeed> Archive()
    {
        yield return Closed(nordvind, Cabin, "Hytt 3105", Low, "Fönstret i hytten är immigt", 364, Fixed,
            "Rengjort ventilationen");

        (UnitStaffing Unit, ProblemCategory Category, string Location, string Description, string ClosingNote)[]
            templates =
        [
            (nordvind, Cabin, "Hytt 7312", "Dörren går inte att låsa", "Bytt batteri i låset"),
            (gothenburg, SignageAndWayfinding, "Incheckningen", "Skylten visar fel avgång", "Uppdaterat skylten"),
            (sydvind, RestaurantAndShop, "Butik däck 7", "Kortterminalen startar om", "Bytt nätkabel"),
            (frederikshavn, Cleaning, "Väntehallen", "Golvet är halt", "Torkat golvet"),
            (nordvind, SignageAndWayfinding, "Skylt däck 7", "Skylten sitter löst", "Skruvat fast"),
            (sydvind, Cabin, "Hytt 5120", "Elementet går inte att stänga av", "Bytt termostat"),
            (gothenburg, TechnologyAndWifi, "Väntehallen", "Wifi fungerar inte", "Startat om routern"),
            (nordvind, RestaurantAndShop, "Café däck 7", "Kaffeautomaten är tom", "Fyllt på automaten"),
        ];
        ProblemSeverity[] severities = [Low, Medium, High];

        var i = 0;
        for (var daysAgo = 395; daysAgo > 60; daysAgo -= 3, i++)
        {
            var template = templates[i % templates.Length];
            var status = i % 7 == 0 ? CannotBeFixedOnboard : Fixed;
            yield return Closed(template.Unit, template.Category, template.Location, severities[i % severities.Length],
                template.Description, daysAgo, status, template.ClosingNote);
        }
    }

    // Staff report and the shift leader closes. The hour of the day varies with the age, so the problems land on
    // different departures. Most are closed the same shift (M-1), and every fourth a day later.
    private ProblemSeed Closed(UnitStaffing unit, ProblemCategory category, string location, ProblemSeverity severity,
        string description, int daysAgo, ProblemStatus status, string closingNote)
    {
        var createdAt = Ago(days: daysAgo, hours: daysAgo % 23);
        var closeAfter = daysAgo % 4 == 0 ? TimeSpan.FromHours(26) : TimeSpan.FromMinutes(90);
        return new ProblemSeed(unit, category, location, severity, description, createdAt,
            unit.Staff[daysAgo % unit.Staff.Length], new Closing(status, closingNote, closeAfter));
    }

    private Problem ToProblem(ProblemSeed seed)
    {
        var ship = seed.Unit.Ship;
        var problem = new Problem
        {
            ShipId = ship?.Id,
            TerminalId = seed.Unit.Terminal?.Id,
            ReportedDepartureId = ship is null ? null : DepartureAt(ship, seed.CreatedAt).Id,
            Category = seed.Category,
            Location = seed.Location,
            Severity = seed.Severity,
            Description = seed.Description,
            Status = Open,
            AssigneeName = seed.AssigneeName,
            CreatedById = users[seed.ReportedBy].Id,
            CreatedAt = seed.CreatedAt,
        };

        if (seed.Closing is { } closing)
        {
            var closedAt = seed.CreatedAt + closing.After;
            problem.Status = closing.Status;
            problem.ClosingNote = closing.Note;
            problem.ClosedById = users[seed.Unit.ShiftLeader].Id;
            problem.ClosedAt = closedAt;
            problem.ResolvedDepartureId = ship is null ? null : DepartureAt(ship, closedAt).Id;
        }

        return problem;
    }

    private HandoverNote Note(UnitStaffing unit, string text, DateTimeOffset createdAt) => new()
    {
        ShipId = unit.Ship?.Id,
        TerminalId = unit.Terminal?.Id,
        Text = text,
        CreatedById = users[unit.ShiftLeader].Id,
        CreatedAt = createdAt,
    };

    private PassengerMessage Message(
        UnitStaffing unit, string text, DateTimeOffset createdAt, DateTimeOffset? hiddenAt = null)
    {
        var shiftLeaderId = users[unit.ShiftLeader].Id;
        return new PassengerMessage
        {
            DepartureId = DepartureAt(unit.Ship!, now).Id,
            Text = text,
            IsHidden = hiddenAt is not null,
            CreatedById = shiftLeaderId,
            CreatedAt = createdAt,
            ChangedById = hiddenAt is null ? null : shiftLeaderId,
            ChangedAt = hiddenAt,
        };
    }

    private Departure DepartureAt(Ship ship, DateTimeOffset time) =>
        departuresByShip[ship.Id].First(d => d.ArrivesAt > time);

    // The current shift started when the ship arrived from its previous departure.
    private DateTimeOffset CurrentShiftStart(UnitStaffing unit) =>
        departuresByShip[unit.Ship!.Id].Last(d => d.ArrivesAt <= now).ArrivesAt;

    private DateTimeOffset DuringCurrentShift(UnitStaffing unit, double share)
    {
        var start = CurrentShiftStart(unit);
        return start + ((now - start) * share);
    }

    private DateTimeOffset Ago(int days = 0, int hours = 0, int minutes = 0) =>
        now - new TimeSpan(days, hours, minutes, 0);

    private sealed record UnitStaffing(Ship? Ship, Terminal? Terminal, string ShiftLeader, string[] Staff);

    private sealed record Closing(ProblemStatus Status, string Note, TimeSpan After);

    private sealed record ProblemSeed(
        UnitStaffing Unit,
        ProblemCategory Category,
        string Location,
        ProblemSeverity Severity,
        string Description,
        DateTimeOffset CreatedAt,
        string ReportedBy,
        Closing? Closing = null,
        string? AssigneeName = null);
}
