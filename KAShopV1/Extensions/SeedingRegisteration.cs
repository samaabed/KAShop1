using KAShop.PL.Utils;

namespace KAShop.PL.Extensions
{
    public static class SeedingRegisteration
    {
        public static IServiceCollection AddSeeders(this IServiceCollection services)
        {
            services.AddScoped<ISeedData, RoleSeedData>();
            return services;
        }
    }
}
