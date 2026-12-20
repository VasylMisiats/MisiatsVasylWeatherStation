using Microsoft.Extensions.DependencyInjection;

namespace MisiatsVasylWeatherStation
{
    public partial class App : Application
    {
        public static HttpClient Http = new();
        public static WeatherViewModel MainViewModel = new();

        public App()
        {
            InitializeComponent();
            Http.DefaultRequestHeaders.UserAgent.ParseAdd("WeatherStation/1.0");
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
