namespace MisiatsVasylWeatherStation
{
    public partial class ActivitiesPage : ContentPage
    {
        private WeatherViewModel _viewModel;

        public ActivitiesPage()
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

            await _viewModel.RefreshActivityForecastsAsync();
        }

        private async void AddActivity_Clicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(ActivityEditPage));
        }

        private async void EditActivity_Clicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string activityId)
            {
                await Shell.Current.GoToAsync($"{nameof(ActivityEditPage)}?id={activityId}");
            }
        }
    }
}