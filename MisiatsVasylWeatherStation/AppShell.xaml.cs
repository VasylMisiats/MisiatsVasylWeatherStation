namespace MisiatsVasylWeatherStation
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(nameof(ActivityEditPage), typeof(ActivityEditPage));
        }
    }
}
