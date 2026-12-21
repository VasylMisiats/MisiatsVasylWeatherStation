namespace MisiatsVasylWeatherStation
{
    public partial class MainPage : ContentPage
    {
        private WeatherViewModel _viewModel;

        public MainPage()
        {
            InitializeComponent();

            // Use the shared ViewModel from App so all tabs stay in sync
            _viewModel = App.MainViewModel;
            BindingContext = _viewModel;
        }

        // Runs every time the user navigates back to the Weather tab
        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Load saved JSON files and preferences only once when the app starts
            if (!_viewModel.IsLoaded)
            {
                await _viewModel.LoadDataAsync();
            }

            // Show the custom photo if the current city has one saved
            UpdateCustomImage();
        }

        // Triggered when the user picks a different city from the dropdown
        private async void CityPicker_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateCustomImage();
            await AnimateWeatherCardAsync();
        }

        // Quick-switch handler for the horizontal "Recently Viewed" buttons
        private async void RecentCity_Clicked(object sender, EventArgs e)
        {
            // Read the city name passed through the button's CommandParameter
            if (sender is Button btn && btn.CommandParameter is string cityName)
            {
                _viewModel.SelectCityByName(cityName);
                UpdateCustomImage();
                await AnimateWeatherCardAsync();
            }
        }

        // Subtle fade-in and scale-up animation so weather updates feel responsive
        private async Task AnimateWeatherCardAsync()
        {
            if (CurrentWeatherCard == null) return;

            // Start slightly faded and scaled down
            CurrentWeatherCard.Opacity = 0.4;
            CurrentWeatherCard.Scale = 0.97;

            // Run both animations at the same time over 220ms
            await Task.WhenAll(
                CurrentWeatherCard.FadeToAsync(1.0, 220, Easing.CubicOut),
                CurrentWeatherCard.ScaleToAsync(1.0, 220, Easing.CubicOut)
            );
        }

        // Forces a fresh API call, bypassing the 30-minute local cache
        private async void RefreshButton_Clicked(object sender, EventArgs e)
        {
            await _viewModel.DownloadWeatherForSelectedAsync(true);
            await AnimateWeatherCardAsync();
        }

        // Toggles the favourite status for the selected city and saves locations.json
        private async void FavButton_Clicked(object sender, EventArgs e)
        {
            if (_viewModel.SelectedLocation != null)
            {
                var current = _viewModel.SelectedLocation;
                current.IsFavourite = !current.IsFavourite;
                await _viewModel.SaveLocationsAsync();

                // Reset Picker source so the "(Fav)" label updates immediately, then keep the same city selected
                CityPicker.ItemsSource = null;
                CityPicker.ItemsSource = _viewModel.Locations;
                CityPicker.SelectedItem = current;
            }
        }

        // Lets the user pick a custom image for the current city using FilePicker
        private async void PickImageButton_Clicked(object sender, EventArgs e)
        {
            if (_viewModel.SelectedLocation == null) return;

            try
            {
                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Select city image",
                    FileTypes = FilePickerFileType.Images
                });

                if (result != null)
                {
                    // Keep the original file extension, defaulting to .jpg if missing
                    string extension = Path.GetExtension(result.FileName);
                    if (string.IsNullOrWhiteSpace(extension)) extension = ".jpg";

                    // Give the copy a unique filename so different cities don't overwrite each other
                    string uniqueName = $"{_viewModel.SelectedLocation.Name}_{Guid.NewGuid():N}{extension}";
                    string targetFile = Path.Combine(FileSystem.Current.AppDataDirectory, uniqueName);

                    // Copy image into AppDataDirectory so it still loads after restarting the app on Android/Windows
                    using Stream sourceStream = await result.OpenReadAsync();
                    using FileStream localFileStream = File.Create(targetFile);
                    await sourceStream.CopyToAsync(localFileStream);

                    // Save the new file path to the city and refresh the Image control
                    _viewModel.SelectedLocation.CustomImagePath = targetFile;
                    await _viewModel.SaveLocationsAsync();
                    UpdateCustomImage();
                }
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Error", "Could not load image: " + ex.Message, "OK");
            }
        }

        // Displays the saved custom city photo if the file exists, otherwise hides the Image
        private void UpdateCustomImage()
        {
            if (_viewModel.SelectedLocation != null && !string.IsNullOrEmpty(_viewModel.SelectedLocation.CustomImagePath))
            {
                // Verify the file is still on disk to avoid crashes if it was removed
                if (File.Exists(_viewModel.SelectedLocation.CustomImagePath))
                {
                    CityImageDisplay.Source = ImageSource.FromFile(_viewModel.SelectedLocation.CustomImagePath);
                    CityImageDisplay.IsVisible = true;
                    return;
                }
            }

            // Clear old image when switching to a city without a custom photo
            CityImageDisplay.Source = null;
            CityImageDisplay.IsVisible = false;
        }

        // Opens the Open-Meteo website in the device browser (CC-BY 4.0 attribution)
        private async void OpenOpenMeteo_Tapped(object sender, TappedEventArgs e)
        {
            try
            {
                await Launcher.Default.OpenAsync("https://open-meteo.com/");
            }
            catch
            {
                await DisplayAlertAsync("Error", "Unable to open the Open-Meteo website.", "OK");
            }
        }
    }
}