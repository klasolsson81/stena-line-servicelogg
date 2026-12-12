using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.Api.Setup;

// IDepartureRepository is registered with the problems, which use it too.
public static class PassengerMessagesSetup
{
    public static IServiceCollection AddPassengerMessages(this IServiceCollection services)
    {
        services.AddScoped<IPassengerMessageRepository, PassengerMessageRepository>();
        services.AddScoped<IPassengerMessageService, PassengerMessageService>();
        return services;
    }
}
