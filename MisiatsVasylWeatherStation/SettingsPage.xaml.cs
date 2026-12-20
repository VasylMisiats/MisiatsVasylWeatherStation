namespace MisiatsVasylWeatherStation
{
    public partial class SettingsPage : ContentPage
    {
        private WeatherViewModel _viewModel;

        public SettingsPage()
        {
            InitializeComponent();
            _viewModel = App.MainViewModel;
            BindingContext = _viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (!_viewModel.IsLoaded)
            {
                await _viewModel.LoadDataAsync();
            }
        }

        private async void ClearCache_Clicked(object sender, EventArgs e)
        {
            await _viewModel.ClearCacheAsync();
            await DisplayAlertAsync("Cache Cleared", "Cached weather data was cleared and refreshed.", "OK");
        }

        private async void ResetSettings_Clicked(object sender, EventArgs e)
        {
            _viewModel.ResetSettings();
            await DisplayAlertAsync("Settings Reset", "All settings have been restored to defaults.", "OK");
        }
    }
}