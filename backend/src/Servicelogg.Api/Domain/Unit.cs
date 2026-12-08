namespace Servicelogg.Api.Domain;

// A ship or a terminal. Ships and terminals have ids of their own, so the same id can be both, and the type tells
// which.
public record Unit(UnitType Type, int Id);
