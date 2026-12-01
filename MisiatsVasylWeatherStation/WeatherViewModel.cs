using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace WeatherStation
{
    // ViewModel for managing locations and downloading/caching weather data
    public class WeatherViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<LocationItem> _locations = new();
        private ObservableCollection<DailyForecastItem> _dailyForecasts = new();
        private LocationItem _selectedLocation;
        private bool _isLoading = false;
        private string _errorMessage = "";

        private string _currentTempDisplay = "--";
        private string _feelsLikeDisplay = "--";
        private string _windDisplay = "--";
        private string _humidityDisplay = "--";
        private string _conditionDisplay = "";
        private string _conditionIcon = "cloudy.png";
        private string _lastUpdatedDisplay = "";

        // Stores cached forecasts by city name
        private Dictionary<string, WeatherApiResponse> _forecastCache = new();

        public ObservableCollection<LocationItem> Locations
        {
            get => _locations;
            set
            {
                if (_locations != value)
                {
                    _locations = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<DailyForecastItem> DailyForecasts
        {
            get => _dailyForecasts;
            set
            {
                if (_dailyForecasts != value)
                {
                    _dailyForecasts = value;
                    OnPropertyChanged();
                }
            }
        }

        public LocationItem SelectedLocation
        {
            get => _selectedLocation;
            set
            {
                if (_selectedLocation != value && value != null)
                {
                    _selectedLocation = value;
                    Preferences.Default.Set("LastSelectedCity", value.Name);
                    OnPropertyChanged();
                    _ = DownloadWeatherAsync(false);
                }
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { if (_isLoading != value) { _isLoading = value; OnPropertyChanged(); } }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set { if (_errorMessage != value) { _errorMessage = value; OnPropertyChanged(); } }
        }

        public string CurrentTempDisplay
        {
            get => _currentTempDisplay;
            set { if (_currentTempDisplay != value) { _currentTempDisplay = value; OnPropertyChanged(); } }
        }

        public string FeelsLikeDisplay
        {
            get => _feelsLikeDisplay;
            set { if (_feelsLikeDisplay != value) { _feelsLikeDisplay = value; OnPropertyChanged(); } }
        }

        public string WindDisplay
        {
            get => _windDisplay;
            set { if (_windDisplay != value) { _windDisplay = value; OnPropertyChanged(); } }
        }

        public string HumidityDisplay
        {
            get => _humidityDisplay;
            set { if (_humidityDisplay != value) { _humidityDisplay = value; OnPropertyChanged(); } }
        }

        public string ConditionDisplay
        {
            get => _conditionDisplay;
            set { if (_conditionDisplay != value) { _conditionDisplay = value; OnPropertyChanged(); } }
        }

        public string ConditionIcon
        {
            get => _conditionIcon;
            set { if (_conditionIcon != value) { _conditionIcon = value; OnPropertyChanged(); } }
        }

        public string LastUpdatedDisplay
        {
            get => _lastUpdatedDisplay;
            set { if (_lastUpdatedDisplay != value) { _lastUpdatedDisplay = value; OnPropertyChanged(); } }
        }

        public bool IsLoaded { get; private set; } = false;

        // Loads saved locations and cached forecasts from JSON files on startup
        public async Task LoadSavedDataAsync()
        {
            try
            {
                string locFile = Path.Combine(FileSystem.Current.AppDataDirectory, "locations.json");
                if (File.Exists(locFile))
                {
                    string text = await File.ReadAllTextAsync(locFile);
                    Locations = JsonSerializer.Deserialize<ObservableCollection<LocationItem>>(text);
                }
                else
                {
                    Locations = GetDefaultLocations();
                }

                string cacheFile = Path.Combine(FileSystem.Current.AppDataDirectory, "weather_cache.json");
                if (File.Exists(cacheFile))
                {
                    string cacheText = await File.ReadAllTextAsync(cacheFile);
                    _forecastCache = JsonSerializer.Deserialize<Dictionary<string, WeatherApiResponse>>(cacheText) ?? new();
                }
            }
            catch
            {
                // If saved JSON is damaged, fall back to defaults without crashing
                Locations = GetDefaultLocations();
                _forecastCache = new();
            }

            string lastCity = Preferences.Default.Get("LastSelectedCity", "Dublin");
            SelectedLocation = Locations.FirstOrDefault(l => l.Name == lastCity) ?? Locations[0];
            IsLoaded = true;
        }

        // Downloads weather from Open-Meteo or uses cache if retrieved within the last 30 minutes
        public async Task DownloadWeatherAsync(bool forceRefresh)
        {
            if (SelectedLocation == null) return;

            IsLoading = true;
            ErrorMessage = "";

            try
            {
                string city = SelectedLocation.Name;

                if (!forceRefresh && _forecastCache.ContainsKey(city))
                {
                    WeatherApiResponse cached = _forecastCache[city];
                    if ((DateTime.Now - cached.RetrievedAt).TotalMinutes < 30)
                    {
                        UpdateDisplay(cached);
                        return;
                    }
                }

                string lat = SelectedLocation.Latitude.ToString(CultureInfo.InvariantCulture);
                string lon = SelectedLocation.Longitude.ToString(CultureInfo.InvariantCulture);
                string url = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
                             "&current=temperature_2m,relative_humidity_2m,apparent_temperature,precipitation,weather_code,wind_speed_10m" +
                             "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto";

                using var response = await App.Http.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    string text = await response.Content.ReadAsStringAsync();
                    var data = JsonSerializer.Deserialize<WeatherApiResponse>(text);
                    if (data != null)
                    {
                        data.RetrievedAt = DateTime.Now;
                        _forecastCache[city] = data;
                        await SaveCacheAsync();
                        UpdateDisplay(data);
                    }
                }
            }
            catch (Exception ex)
            {
                // Use cached data if the internet connection fails
                if (_forecastCache.ContainsKey(SelectedLocation.Name))
                {
                    UpdateDisplay(_forecastCache[SelectedLocation.Name]);
                    ErrorMessage = "Offline: using cached forecast.";
                }
                else
                {
                    ErrorMessage = ex.Message;
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void UpdateDisplay(WeatherApiResponse data)
        {
            if (data.current != null)
            {
                CurrentTempDisplay = $"{data.current.temperature_2m:F1} °C";
                FeelsLikeDisplay = $"Feels like: {data.current.apparent_temperature:F1} °C";
                WindDisplay = $"Wind: {data.current.wind_speed_10m:F1} km/h";
                HumidityDisplay = $"Humidity: {data.current.relative_humidity_2m}%";
                ConditionDisplay = DailyForecastItem.GetDescription(data.current.weather_code);
                ConditionIcon = DailyForecastItem.GetImageFile(data.current.weather_code);
            }

            LastUpdatedDisplay = "Retrieved: " + data.RetrievedAt.ToString("dd/MM/yyyy HH:mm");

            var days = new ObservableCollection<DailyForecastItem>();
            if (data.daily != null && data.daily.time != null)
            {
                for (int i = 0; i < data.daily.time.Count; i++)
                {
                    days.Add(new DailyForecastItem
                    {
                        DateText = data.daily.time[i],
                        WeatherCode = data.daily.weather_code[i],
                        TempDisplay = $"{data.daily.temperature_2m_max[i]:F1} °C / {data.daily.temperature_2m_min[i]:F1} °C",
                        RainProbability = data.daily.precipitation_probability_max[i]
                    });
                }
            }
            DailyForecasts = days;
        }

        public async Task SaveLocationsAsync()
        {
            string locFile = Path.Combine(FileSystem.Current.AppDataDirectory, "locations.json");
            string json = JsonSerializer.Serialize(Locations);
            await File.WriteAllTextAsync(locFile, json);
        }

        private async Task SaveCacheAsync()
        {
            string cacheFile = Path.Combine(FileSystem.Current.AppDataDirectory, "weather_cache.json");
            string json = JsonSerializer.Serialize(_forecastCache);
            await File.WriteAllTextAsync(cacheFile, json);
        }

        private ObservableCollection<LocationItem> GetDefaultLocations()
        {
            return new ObservableCollection<LocationItem>
            {
                new LocationItem { Name = "Dublin", Country = "Ireland", Latitude = 53.35, Longitude = -6.26, IsFavourite = true },
                new LocationItem { Name = "Cork", Country = "Ireland", Latitude = 51.90, Longitude = -8.47, IsFavourite = false },
                new LocationItem { Name = "Galway", Country = "Ireland", Latitude = 53.27, Longitude = -9.05, IsFavourite = true },
                new LocationItem { Name = "London", Country = "UK", Latitude = 51.51, Longitude = -0.13, IsFavourite = false },
                new LocationItem { Name = "Paris", Country = "France", Latitude = 48.85, Longitude = 2.35, IsFavourite = false },
                new LocationItem { Name = "Tokyo", Country = "Japan", Latitude = 35.68, Longitude = 139.69, IsFavourite = false }
            };
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
