using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

public static class HandoverNotesSetup
{
    public static IServiceCollection AddHandoverNotes(this IServiceCollection services)
    {
        services.AddScoped<IHandoverNoteRepository, HandoverNoteRepository>();
        services.AddScoped<IHandoverNoteService, HandoverNoteService>();
        return services;
    }
}
