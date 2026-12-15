
using Microsoft.Extensions.DependencyInjection;

namespace ITS440FinalProject
{
    public partial class App : Application
    {
        private readonly IServiceProvider services;

        public App(IServiceProvider services)
        {
            InitializeComponent();

            this.services = services;
        }

        protected override Window CreateWindow(
            IActivationState? activationState)
        {
            var mainPage = services.GetRequiredService<MainPage>();

            return new Window(
                new NavigationPage(mainPage)
                {
                    BarBackgroundColor = Color.FromArgb("#080808"),
                    BarTextColor = Colors.White
                });
        }
    }
}
