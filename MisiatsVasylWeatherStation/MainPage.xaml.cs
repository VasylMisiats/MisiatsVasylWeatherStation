
namespace MisiatsVasylWeatherStation
{
    public partial class MainPage : ContentPage
    {
        private WeatherViewModel _viewModel;

        public MainPage()
        {
            InitializeComponent();
            _viewModel = App.MainViewModel;
            BindingContext = _viewModel;
        }

            private async void RecentCity_Clicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string cityName)
            {
                _viewModel.SelectCityByName(cityName);
                await AnimateWeatherCardAsync();
            }
        }

        private async Task AnimateWeatherCardAsync()
        {
            if (CurrentWeatherCard == null) return;

            CurrentWeatherCard.Opacity = 0.4;
            CurrentWeatherCard.Scale = 0.97;

            await Task.WhenAll(
                CurrentWeatherCard.FadeToAsync(1.0, 220, Easing.CubicOut),
                CurrentWeatherCard.ScaleToAsync(1.0, 220, Easing.CubicOut)
            );
        }

        

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (!_viewModel.IsLoaded)
            {
                await _viewModel.LoadDataAsync();
                await _viewModel.DownloadWeatherForSelectedAsync(false);
            }
            UpdateCustomImage();
        }

        private async void RefreshButton_Clicked(object sender, EventArgs e)
        {
            await _viewModel.DownloadWeatherForSelectedAsync(true);
        }

        private async void FavButton_Clicked(object sender, EventArgs e)
        {
            if (_viewModel.SelectedLocation != null)
            {
                _viewModel.SelectedLocation.IsFavourite = !_viewModel.SelectedLocation.IsFavourite;
                await _viewModel.SaveLocationsAsync();
                CityPicker.ItemsSource = null;
                CityPicker.ItemsSource = _viewModel.Locations;
            }
        }

        // Выбор кастомного изображения через FilePicker (пункт 5.4)
        private async void PickImageButton_Clicked(object sender, EventArgs e)
        {
            try
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Select city image",
                    FileTypes = FilePickerFileType.Images
                });

                if (result != null)
                {
                    string targetFile = Path.Combine(FileSystem.Current.AppDataDirectory, result.FileName);
                    using Stream sourceStream = await result.OpenReadAsync();
                    using FileStream localFileStream = File.OpenWrite(targetFile);
                    await sourceStream.CopyToAsync(localFileStream);

                    if (_viewModel.SelectedLocation != null)
                    {
                        _viewModel.SelectedLocation.CustomImagePath = targetFile;
                        await _viewModel.SaveLocationsAsync();
                        UpdateCustomImage();
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Error", "Could not load image: " + ex.Message, "OK");
            }
        }

        private void UpdateCustomImage()
        {
            if (_viewModel.SelectedLocation != null && !string.IsNullOrEmpty(_viewModel.SelectedLocation.CustomImagePath))
            {
                if (File.Exists(_viewModel.SelectedLocation.CustomImagePath))
                {
                    CityImageDisplay.Source = ImageSource.FromFile(_viewModel.SelectedLocation.CustomImagePath);
                    CityImageDisplay.IsVisible = true;
                    return;
                }
            }
            CityImageDisplay.IsVisible = false;
        }

        private async void OpenOpenMeteo_Tapped(object sender, TappedEventArgs e)
        {
            await Launcher.Default.OpenAsync("https://open-meteo.com/");
        }
    }
}
