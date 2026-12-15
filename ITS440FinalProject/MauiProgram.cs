
using ITS440FinalProject.DBRepository;
using ITS440FinalProject.Services;
using Microsoft.Extensions.Logging;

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
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");

                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Register application services
            builder.Services.AddSingleton<IProductService, MockProductService>();
            builder.Services.AddSingleton<IUserService, MockUserService>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddSingleton<ICartService, MockCartService>();
            builder.Services.AddSingleton<ShippingCalculatorService>();
            builder.Services.AddSingleton<IOrderService, MockOrderService>();

            string dbPath = Path.Combine(FileSystem.AppDataDirectory, "shopApp.db3");
            LocalDBRepo localDBRepo = new LocalDBRepo(dbPath);
            builder.Services.AddSingleton(localDBRepo);
#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
