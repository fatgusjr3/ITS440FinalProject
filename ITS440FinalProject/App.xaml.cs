
using ITS440FinalProject.DBRepository;
using Microsoft.Extensions.DependencyInjection;

namespace ITS440FinalProject
{
    public partial class App : Application
    {
        private readonly IServiceProvider services;
        public static LocalDBRepo LDBRepo { get; set; }

        public App(IServiceProvider services, LocalDBRepo localDBRepo)
        {
            InitializeComponent();

            this.services = services;
            LDBRepo = localDBRepo;
            LDBRepo.InitDB(); //initialize the database and create the tables.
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
