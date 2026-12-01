namespace WeatherStation
{
    public partial class MainPage : ContentPage
    {
        private WeatherViewModel _viewmodel;
        private bool? _isWide;

        public MainPage()
        {
            InitializeComponent();
            _viewmodel = App.MainViewModel;
            BindingContext = _viewmodel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (!_viewmodel.IsLoaded)
            {
                await _viewmodel.LoadSavedDataAsync();
            }
        }

        private async void RefreshButton_Clicked(object sender, EventArgs e)
        {
            await _viewmodel.DownloadWeatherAsync(true);
        }

        // Opens Open-Meteo website as required by CC-BY 4.0 attribution terms
        private async void CreditButton_Clicked(object sender, EventArgs e)
        {
            await Launcher.Default.OpenAsync("https://open-meteo.com/");
        }

        // Switches between side-by-side layout on desktop and stacked layout on phone
        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);

            bool isWide = width > 700;
            if (isWide == _isWide)
            {
                return;
            }
            _isWide = isWide;

            MainGrid.RowDefinitions.Clear();
            MainGrid.ColumnDefinitions.Clear();

            if (isWide)
            {
                MainGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
                MainGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(2, GridUnitType.Star)));
                Grid.SetRow(CurrentWeatherStack, 0);
                Grid.SetColumn(CurrentWeatherStack, 0);
                Grid.SetRow(ForecastGrid, 0);
                Grid.SetColumn(ForecastGrid, 1);
            }
            else
            {
                MainGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                MainGrid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
                Grid.SetRow(CurrentWeatherStack, 0);
                Grid.SetColumn(CurrentWeatherStack, 0);
                Grid.SetRow(ForecastGrid, 1);
                Grid.SetColumn(ForecastGrid, 0);
            }
        }
    }
}