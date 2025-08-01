using Templete.Infrastructure.DataConfig;
using Templete.Infrastructure.Repositories;

namespace OrderTest.Api.Extensions
{
    public static class InfrastractureServiceExtensions
    {

        public static IServiceCollection AddInfrastractureService(this IServiceCollection services)
        {
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
            services.AddScoped(typeof(IImageServices), typeof(ImageServices));
            var mappingConfig = TypeAdapterConfig.GlobalSettings;
            mappingConfig.Scan(AppDomain.CurrentDomain.GetAssemblies());
            services.AddSingleton<IMapper>(new Mapper(mappingConfig));

            return services;
        }

    }
}
