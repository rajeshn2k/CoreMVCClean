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

            // --------------------------------------------------
            // Book API
            // --------------------------------------------------

            services.AddHttpClient<BookDirector>(client =>
            {
                client.BaseAddress = new Uri(configuration["bookAPIUrl"]!);
            });

            // --------------------------------------------------
            // Person API
            // --------------------------------------------------

            services.AddHttpClient<PersonDirector>(client =>
            {
                client.BaseAddress = new Uri(configuration["personAPIUrl"]!);
            });

            return services;
        }
    }
}