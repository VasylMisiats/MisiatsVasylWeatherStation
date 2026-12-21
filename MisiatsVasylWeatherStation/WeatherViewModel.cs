using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace MisiatsVasylWeatherStation
{
    public class WeatherViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<LocationItem> _locations = new();
        private ObservableCollection<DailyForecastItem> _dailyForecasts = new();

        private LocationItem? _selectedLocation;
        private LocationItem? _defaultLocation;
        private bool _isLoading = false;
        private string _errorMessage = "";
        private string _currentTempDisplay = "--";
        private string _feelsLikeDisplay = "--";
        private string _windDisplay = "--";
        private string _humidityDisplay = "--";
        private string _conditionDisplay = "Select a city";
        private string _conditionIcon = "cloudy.png";
        private string _lastUpdatedDisplay = "";

        private Dictionary<string, WeatherApiResponse> _forecastCache = new();

        public List<string> WindUnits { get; } = new() { "km/h", "mph", "m/s" };

        public ObservableCollection<LocationItem> Locations
        {
            get => _locations;
            set { _locations = value; OnPropertyChanged(); }
        }

        public ObservableCollection<DailyForecastItem> DailyForecasts
        {
            get => _dailyForecasts;
            set { _dailyForecasts = value; OnPropertyChanged(); }
        }

        public LocationItem? SelectedLocation
        {
            get => _selectedLocation;
            set
            {
                if (_selectedLocation != value && value != null)
                {
                    _selectedLocation = value;
                    Preferences.Default.Set("LastSelectedCity", value.Name);
                    AddToRecentCities(value.Name);
                    OnPropertyChanged();
                    _ = DownloadWeatherForSelectedAsync(false);
                }
            }
        }

        public LocationItem? DefaultLocation
        {
            get => _defaultLocation;
            set
            {
                if (_defaultLocation != value && value != null)
                {
                    _defaultLocation = value;
                    Preferences.Default.Set("DefaultCity", value.Name);
                    OnPropertyChanged();
                }
            }
        }

        public bool UseFahrenheit
        {
            get => Preferences.Default.Get("UseFahrenheit", false);
            set
            {
                Preferences.Default.Set("UseFahrenheit", value);
                OnPropertyChanged();
                RefreshFormattedValues();
            }
        }

        private ObservableCollection<string> _recentCities = new();

        public ObservableCollection<string> RecentCities
        {
            get => _recentCities;
            set
            {
                _recentCities = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasRecentCities));
            }
        }

        public bool HasRecentCities => RecentCities.Count > 0;

        private ObservableCollection<WeatherActivity> _activities = new();

        public List<string> ActivityCategories { get; } = new() { "Outdoor", "Sport", "Travel", "Indoor" };

        public ObservableCollection<WeatherActivity> Activities
        {
            get => _activities;
            set { _activities = value; OnPropertyChanged(); }
        }

        public string WindUnit
        {
            get => Preferences.Default.Get("WindUnit", "km/h");
            set
            {
                Preferences.Default.Set("WindUnit", value);
                OnPropertyChanged();
                RefreshFormattedValues();
            }
        }

        public bool IsDarkMode
        {
            get => Preferences.Default.Get("IsDarkMode", false);
            set
            {
                Preferences.Default.Set("IsDarkMode", value);
                if (Application.Current != null)
                    Application.Current.UserAppTheme = value ? AppTheme.Dark : AppTheme.Light;
                OnPropertyChanged();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); }
        }

        public string CurrentTempDisplay
        {
            get => _currentTempDisplay;
            set { _currentTempDisplay = value; OnPropertyChanged(); }
        }

        public string FeelsLikeDisplay
        {
            get => _feelsLikeDisplay;
            set { _feelsLikeDisplay = value; OnPropertyChanged(); }
        }

        public string WindDisplay
        {
            get => _windDisplay;
            set { _windDisplay = value; OnPropertyChanged(); }
        }

        public string HumidityDisplay
        {
            get => _humidityDisplay;
            set { _humidityDisplay = value; OnPropertyChanged(); }
        }

        public string ConditionDisplay
        {
            get => _conditionDisplay;
            set { _conditionDisplay = value; OnPropertyChanged(); }
        }

        public string ConditionIcon
        {
            get => _conditionIcon;
            set { _conditionIcon = value; OnPropertyChanged(); }
        }

        public string LastUpdatedDisplay
        {
            get => _lastUpdatedDisplay;
            set { _lastUpdatedDisplay = value; OnPropertyChanged(); }
        }

        public bool IsLoaded { get; private set; } = false;

        private List<LocationItem> _allLocations = new();

        public async Task LoadDataAsync()
        {
            if (IsLoaded) return;

            if (Application.Current != null)
                Application.Current.UserAppTheme = IsDarkMode ? AppTheme.Dark : AppTheme.Light;

            try
            {
                string path = Path.Combine(FileSystem.Current.AppDataDirectory, "locations.json");
                if (File.Exists(path))
                {
                    string json = await File.ReadAllTextAsync(path);
                    _allLocations = JsonSerializer.Deserialize<List<LocationItem>>(json) ?? GetDefaultLocations();
                }
                else
                {
                    _allLocations = GetDefaultLocations();
                }

                string cachePath = Path.Combine(FileSystem.Current.AppDataDirectory, "weather_cache.json");
                if (File.Exists(cachePath))
                {
                    string cacheJson = await File.ReadAllTextAsync(cachePath);
                    _forecastCache = JsonSerializer.Deserialize<Dictionary<string, WeatherApiResponse>>(cacheJson) ?? new();
                }
            }
            catch
            {
                _allLocations = GetDefaultLocations();
                _forecastCache = new();
            }

            Locations = new ObservableCollection<LocationItem>(_allLocations);

            string defaultCity = Preferences.Default.Get("DefaultCity", "Dublin");
            _defaultLocation = Locations.FirstOrDefault(l => l.Name == defaultCity) ?? Locations.FirstOrDefault();
            OnPropertyChanged(nameof(DefaultLocation));

            LoadRecentCities();
            SelectedLocation = _defaultLocation;

            await LoadActivitiesAsync();

            IsLoaded = true;
        }

        public async Task DownloadWeatherForSelectedAsync(bool forceRefresh)
        {
            if (SelectedLocation == null) return;

            IsLoading = true;
            ErrorMessage = "";

            try
            {
                string cityName = SelectedLocation.Name;

                // Use cached forecast if retrieved less than 30 minutes ago
                if (!forceRefresh && _forecastCache.TryGetValue(cityName, out var cached))
                {
                    if ((DateTime.Now - cached.RetrievedAt).TotalMinutes < 30)
                    {
                        ApplyData(cached);
                        IsLoading = false;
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
                    var weatherData = JsonSerializer.Deserialize<WeatherApiResponse>(text);
                    if (weatherData != null)
                    {
                        weatherData.RetrievedAt = DateTime.Now;
                        _forecastCache[cityName] = weatherData;
                        await SaveCacheAsync();
                        ApplyData(weatherData);
                    }
                }
                else
                {
                    // Fallback to cached data on network error
                    if (_forecastCache.TryGetValue(cityName, out var fallback))
                    {
                        ApplyData(fallback);
                        ErrorMessage = "Offline mode: showing cached forecast.";
                    }
                    else
                    {
                        ErrorMessage = "Failed to load weather from API.";
                    }
                }
            }
            catch (Exception ex)
            {
                if (_forecastCache.TryGetValue(SelectedLocation.Name, out var fallback))
                {
                    ApplyData(fallback);
                    ErrorMessage = "Offline: showing cached forecast.";
                }
                else
                {
                    ErrorMessage = "Error: " + ex.Message;
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task<WeatherApiResponse?> GetWeatherForLocationAsync(LocationItem location, bool forceRefresh = false)
        {
            if (location == null) return null;

            string cityName = location.Name;

            if (!forceRefresh && _forecastCache.TryGetValue(cityName, out var cached))
            {
                if ((DateTime.Now - cached.RetrievedAt).TotalMinutes < 30)
                {
                    return cached;
                }
            }

            try
            {
                string lat = location.Latitude.ToString(CultureInfo.InvariantCulture);
                string lon = location.Longitude.ToString(CultureInfo.InvariantCulture);
                string url = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
                             "&current=temperature_2m,relative_humidity_2m,apparent_temperature,precipitation,weather_code,wind_speed_10m" +
                             "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto";

                using var response = await App.Http.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    string text = await response.Content.ReadAsStringAsync();
                    var weatherData = JsonSerializer.Deserialize<WeatherApiResponse>(text);
                    if (weatherData != null)
                    {
                        weatherData.RetrievedAt = DateTime.Now;
                        _forecastCache[cityName] = weatherData;
                        await SaveCacheAsync();
                        return weatherData;
                    }
                }
            }
            catch
            {
                // Fallback to cached forecast below
            }

            if (_forecastCache.TryGetValue(cityName, out var fallback))
                return fallback;

            return null;
        }

        private void ApplyData(WeatherApiResponse data)
        {
            if (data.current != null)
            {
                CurrentTempDisplay = FormatTemp(data.current.temperature_2m);
                FeelsLikeDisplay = "Feels like: " + FormatTemp(data.current.apparent_temperature);
                WindDisplay = "Wind: " + FormatWind(data.current.wind_speed_10m);
                HumidityDisplay = "Humidity: " + data.current.relative_humidity_2m + "%";
                ConditionDisplay = DailyForecastItem.GetDescription(data.current.weather_code);
                ConditionIcon = DailyForecastItem.GetImageFile(data.current.weather_code);
            }

            LastUpdatedDisplay = "Last updated: " + data.RetrievedAt.ToString("HH:mm");

            var list = new ObservableCollection<DailyForecastItem>();
            if (data.daily != null && data.daily.time != null)
            {
                for (int i = 0; i < data.daily.time.Count; i++)
                {
                    string dateStr = data.daily.time[i];
                    if (DateTime.TryParse(dateStr, out DateTime parsed))
                        dateStr = parsed.ToString("ddd, dd MMM");

                    double maxC = i < data.daily.temperature_2m_max.Count ? data.daily.temperature_2m_max[i] : 0;
                    double minC = i < data.daily.temperature_2m_min.Count ? data.daily.temperature_2m_min[i] : 0;
                    int code = i < data.daily.weather_code.Count ? data.daily.weather_code[i] : 0;
                    int rain = i < data.daily.precipitation_probability_max.Count ? data.daily.precipitation_probability_max[i] : 0;

                    list.Add(new DailyForecastItem
                    {
                        DateText = dateStr,
                        WeatherCode = code,
                        RainProbability = rain,
                        TempDisplay = FormatTemp(maxC) + " / " + FormatTemp(minC)
                    });
                }
            }
            DailyForecasts = list;
        }

        public void RefreshFormattedValues()
        {
            if (SelectedLocation != null && _forecastCache.TryGetValue(SelectedLocation.Name, out var cached))
            {
                ApplyData(cached);
            }
        }

        public async Task ClearCacheAsync()
        {
            _forecastCache.Clear();
            string path = Path.Combine(FileSystem.Current.AppDataDirectory, "weather_cache.json");
            if (File.Exists(path))
                File.Delete(path);

            await DownloadWeatherForSelectedAsync(true);
        }

        public void ResetSettings()
        {
            UseFahrenheit = false;
            WindUnit = "km/h";
            IsDarkMode = false;
            DefaultLocation = Locations.FirstOrDefault(l => l.Name == "Dublin") ?? Locations.FirstOrDefault();
        }

        public string FormatTemp(double celsius)
        {
            if (UseFahrenheit)
            {
                double f = (celsius * 9.0 / 5.0) + 32.0;
                return f.ToString("F1") + " °F";
            }
            return celsius.ToString("F1") + " °C";
        }

        public string FormatWind(double kmh)
        {
            if (WindUnit == "m/s")
                return (kmh / 3.6).ToString("F1") + " m/s";
            if (WindUnit == "mph")
                return (kmh * 0.621371).ToString("F1") + " mph";
            return kmh.ToString("F1") + " km/h";
        }

        public async Task SaveLocationsAsync()
        {
            string path = Path.Combine(FileSystem.Current.AppDataDirectory, "locations.json");
            string json = JsonSerializer.Serialize(_allLocations);
            await File.WriteAllTextAsync(path, json);
        }

        private async Task SaveCacheAsync()
        {
            string path = Path.Combine(FileSystem.Current.AppDataDirectory, "weather_cache.json");
            string json = JsonSerializer.Serialize(_forecastCache);
            await File.WriteAllTextAsync(path, json);
        }

        private List<LocationItem> GetDefaultLocations()
        {
            return new List<LocationItem>
            {
                new() { Name = "Dublin", Country = "Ireland", Latitude = 53.35, Longitude = -6.26, IsFavourite = true },
                new() { Name = "Cork", Country = "Ireland", Latitude = 51.90, Longitude = -8.47, IsFavourite = false },
                new() { Name = "Galway", Country = "Ireland", Latitude = 53.27, Longitude = -9.05, IsFavourite = true },
                new() { Name = "London", Country = "UK", Latitude = 51.51, Longitude = -0.13, IsFavourite = false },
                new() { Name = "Paris", Country = "France", Latitude = 48.85, Longitude = 2.35, IsFavourite = false },
                new() { Name = "Tokyo", Country = "Japan", Latitude = 35.68, Longitude = 139.69, IsFavourite = false }
            };
        }

        public async Task LoadActivitiesAsync()
        {
            try
            {
                string path = Path.Combine(FileSystem.Current.AppDataDirectory, "activities.json");
                if (File.Exists(path))
                {
                    string json = await File.ReadAllTextAsync(path);
                    var list = JsonSerializer.Deserialize<List<WeatherActivity>>(json) ?? GetDefaultActivities();
                    Activities = new ObservableCollection<WeatherActivity>(list.OrderBy(a => a.Date));
                }
                else
                {
                    Activities = new ObservableCollection<WeatherActivity>(GetDefaultActivities().OrderBy(a => a.Date));
                    await SaveActivitiesAsync();
                }
            }
            catch
            {
                Activities = new ObservableCollection<WeatherActivity>(GetDefaultActivities());
            }
        }

        public async Task SaveActivitiesAsync()
        {
            string path = Path.Combine(FileSystem.Current.AppDataDirectory, "activities.json");
            string json = JsonSerializer.Serialize(Activities.ToList());
            await File.WriteAllTextAsync(path, json);
        }

        public async Task AddOrUpdateActivityAsync(WeatherActivity activity)
        {
            var existing = Activities.FirstOrDefault(a => a.Id == activity.Id);
            if (existing != null)
            {
                existing.Title = activity.Title;
                existing.CityName = activity.CityName;
                existing.Date = activity.Date;
                existing.Category = activity.Category;
                existing.Notes = activity.Notes;
            }
            else
            {
                Activities.Add(activity);
            }

            var sorted = Activities.OrderBy(a => a.Date).ToList();
            Activities = new ObservableCollection<WeatherActivity>(sorted);

            await SaveActivitiesAsync();
            await RefreshActivityForecastsAsync();
        }

        public async Task DeleteActivityAsync(string id)
        {
            var existing = Activities.FirstOrDefault(a => a.Id == id);
            if (existing != null)
            {
                Activities.Remove(existing);
                await SaveActivitiesAsync();
            }
        }

        public async Task RefreshActivityForecastsAsync()
        {
            foreach (var activity in Activities)
            {
                var loc = Locations.FirstOrDefault(l => l.Name == activity.CityName);
                if (loc == null)
                {
                    activity.ForecastSummary = "Location not found.";
                    activity.WarningText = "";
                    continue;
                }

                var data = await GetWeatherForLocationAsync(loc, false);
                if (data?.daily?.time == null)
                {
                    activity.ForecastSummary = "Forecast currently unavailable.";
                    activity.WarningText = "";
                    continue;
                }

                string targetDate = activity.Date.ToString("yyyy-MM-dd");
                int index = data.daily.time.IndexOf(targetDate);

                if (index >= 0)
                {
                    double maxC = index < data.daily.temperature_2m_max.Count ? data.daily.temperature_2m_max[index] : 0;
                    double minC = index < data.daily.temperature_2m_min.Count ? data.daily.temperature_2m_min[index] : 0;
                    int code = index < data.daily.weather_code.Count ? data.daily.weather_code[index] : 0;
                    int rain = index < data.daily.precipitation_probability_max.Count ? data.daily.precipitation_probability_max[index] : 0;

                    string condition = DailyForecastItem.GetDescription(code);
                    activity.ForecastIcon = DailyForecastItem.GetImageFile(code);
                    activity.ForecastSummary = $"{FormatTemp(maxC)} / {FormatTemp(minC)} • {condition} • Rain: {rain}%";

                    if (rain >= 50 || code >= 51)
                    {
                        activity.WarningText = "Rain alert: high chance of rain — bring waterproof gear or plan indoors.";
                        activity.WarningColor = Colors.OrangeRed;
                    }
                    else if (maxC <= 5)
                    {
                        activity.WarningText = "Cold weather alert: dress warmly for this activity.";
                        activity.WarningColor = Colors.DodgerBlue;
                    }
                    else
                    {
                        activity.WarningText = "Good weather conditions expected.";
                        activity.WarningColor = Colors.SeaGreen;
                    }
                }
                else
                {
                    activity.ForecastIcon = "cloudy.png";
                    activity.ForecastSummary = "Forecast is available for the next 7 days only.";
                    activity.WarningText = "";
                }
            }
        }

        private List<WeatherActivity> GetDefaultActivities()
        {
            return new List<WeatherActivity>
            {
                new()
                {
                    Title = "Phoenix Park Run",
                    CityName = "Dublin",
                    Date = DateTime.Today.AddDays(1),
                    Category = "Sport",
                    Notes = "5 km morning run along Chesterfield Avenue."
                },
                new()
                {
                    Title = "Coastal Walk",
                    CityName = "Galway",
                    Date = DateTime.Today.AddDays(2),
                    Category = "Outdoor",
                    Notes = "Salthill Promenade walk."
                }
            };
        }

        private void LoadRecentCities()
        {
            string saved = Preferences.Default.Get("RecentCities", "");
            if (string.IsNullOrWhiteSpace(saved))
            {
                RecentCities = new ObservableCollection<string>();
                return;
            }

            var items = saved.Split('|', StringSplitOptions.RemoveEmptyEntries);
            RecentCities = new ObservableCollection<string>(items.Take(5));
        }

        private void AddToRecentCities(string cityName)
        {
            if (string.IsNullOrWhiteSpace(cityName)) return;

            var list = RecentCities.Where(c => c != cityName).ToList();
            list.Insert(0, cityName);
            if (list.Count > 5)
                list = list.Take(5).ToList();

            RecentCities = new ObservableCollection<string>(list);
            Preferences.Default.Set("RecentCities", string.Join("|", list));
        }

        public void SelectCityByName(string cityName)
        {
            var match = Locations.FirstOrDefault(l => l.Name == cityName);
            if (match != null)
            {
                SelectedLocation = match;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}