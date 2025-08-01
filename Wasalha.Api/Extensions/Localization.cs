using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Localization;
using System.Globalization;
using Templete.Application.Localization;

namespace Wasalha.Api.Extensions
{
    public static class Localization
    {

        public static IServiceCollection AddJsonLocalization(this IServiceCollection Service)
        {
            Service.AddSingleton<IStringLocalizerFactory, JsonStringLocalizerFactory>();
            Service.Configure<RequestLocalizationOptions>(options =>
            {
                var supportedCultures = new[]
                {
                        new CultureInfo("en-US"),
                        new CultureInfo("ar-EG")
                    };
                options.DefaultRequestCulture = new RequestCulture(culture: supportedCultures[0]);
                options.SupportedCultures = supportedCultures;
            });
            return Service;
        }

        public static RequestLocalizationOptions localizationOptions()
        {
            var supportedCultures = new[] { "en-US", "ar-EG" };
            var localizationOptions = new RequestLocalizationOptions()
                .SetDefaultCulture(supportedCultures[0])
                .AddSupportedCultures(supportedCultures);
            return localizationOptions;
        }
    }
}
