using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Seed;

public record SeededUnits(FerryRoute Route, Ship Nordvind, Ship Sydvind, Terminal Gothenburg, Terminal Frederikshavn);
