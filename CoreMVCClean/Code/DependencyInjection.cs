using Core.Library.Clean.AdditionalService;

namespace Core.MVC.Clean
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddHttpContextAccessor();

            services.AddTransient<CorrelationIdHandler>();

            // --------------------------------------------------
            // Book API
            // --------------------------------------------------

            services.AddHttpClient<BookDirector>(client =>
            {
                client.BaseAddress = new Uri(configuration["bookAPIUrl"]!);
            }).AddHttpMessageHandler<CorrelationIdHandler>();

            // --------------------------------------------------
            // Person API
            // --------------------------------------------------

            services.AddHttpClient<PersonDirector>(client =>
            {
                client.BaseAddress = new Uri(configuration["personAPIUrl"]!);
            }).AddHttpMessageHandler<CorrelationIdHandler>();

            return services;
        }
    }
}