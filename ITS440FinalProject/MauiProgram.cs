
using Microsoft.Extensions.Logging;
using ITS440FinalProject.Services;

namespace ITS440FinalProject
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont(
                        "OpenSans-Regular.ttf",
                        "OpenSansRegular");

                    fonts.AddFont(
                        "OpenSans-Semibold.ttf",
                        "OpenSansSemibold");
                });

            // Register application services
            builder.Services.AddSingleton<IProductService, MockProductService>();
            builder.Services.AddSingleton<IUserService, MockUserService>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddSingleton<ICartService, MockCartService>();
            builder.Services.AddSingleton<ShippingCalculatorService>();
            builder.Services.AddSingleton<IOrderService, MockOrderService>();
#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
