namespace MisiatsVasylWeatherStation
{
    public partial class ComparePage : ContentPage
    {
        private WeatherViewModel _viewModel;
        private bool _isInitializing = false;
        private bool? _isWideLayout = null;

        public ComparePage()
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

            if (City1Picker.SelectedItem == null && _viewModel.Locations.Count >= 2)
            {
                _isInitializing = true;
                City1Picker.SelectedItem = _viewModel.Locations[0];
                City2Picker.SelectedItem = _viewModel.Locations[3 < _viewModel.Locations.Count ? 3 : 1];
                _isInitializing = false;
            }

            await CompareCitiesAsync(false);
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);
            if (width <= 0) return;

            bool isWide = width >= 650;
            if (_isWideLayout == isWide) return;
            _isWideLayout = isWide;

            if (isWide)
            {
                CompareGrid.ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Star)
                };
                CompareGrid.RowDefinitions = new RowDefinitionCollection
                {
                    new RowDefinition(GridLength.Auto)
                };
                Grid.SetRow(Card1, 0);
                Grid.SetColumn(Card1, 0);
                Grid.SetRow(Card2, 0);
                Grid.SetColumn(Card2, 1);
            }
            else
            {
                CompareGrid.ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Star)
                };
                CompareGrid.RowDefinitions = new RowDefinitionCollection
                {
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Auto)
                };
                Grid.SetRow(Card1, 0);
                Grid.SetColumn(Card1, 0);
                Grid.SetRow(Card2, 1);
                Grid.SetColumn(Card2, 0);
            }
        }

        private async void CityPicker_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            await CompareCitiesAsync(false);
        }

        private async void CompareButton_Clicked(object sender, EventArgs e)
        {
            await CompareCitiesAsync(true);
        }

        private async Task CompareCitiesAsync(bool forceRefresh)
        {
            var city1 = City1Picker.SelectedItem as LocationItem;
            var city2 = City2Picker.SelectedItem as LocationItem;

            if (city1 == null || city2 == null) return;

            if (city1.Name == city2.Name)
            {
                StatusLabel.Text = "Please choose two different cities to compare.";
                StatusLabel.IsVisible = true;
                SummaryBorder.IsVisible = false;
                return;
            }

            StatusLabel.IsVisible = false;
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            try
            {
                var data1 = await _viewModel.GetWeatherForLocationAsync(city1, forceRefresh);
                var data2 = await _viewModel.GetWeatherForLocationAsync(city2, forceRefresh);

                if (data1?.current == null || data2?.current == null)
                {
                    StatusLabel.Text = "Could not load weather for one or both cities.";
                    StatusLabel.IsVisible = true;
                    SummaryBorder.IsVisible = false;
                    return;
                }

                // Populate City 1 card
                City1NameLabel.Text = $"{city1.Name}, {city1.Country}";
                City1Icon.Source = DailyForecastItem.GetImageFile(data1.current.weather_code);
                City1TempLabel.Text = _viewModel.FormatTemp(data1.current.temperature_2m);
                City1ConditionLabel.Text = DailyForecastItem.GetDescription(data1.current.weather_code);
                City1FeelsLikeLabel.Text = "Feels like: " + _viewModel.FormatTemp(data1.current.apparent_temperature);
                City1WindLabel.Text = "Wind: " + _viewModel.FormatWind(data1.current.wind_speed_10m);
                City1HumidityLabel.Text = $"Humidity: {data1.current.relative_humidity_2m}%";
                City1RainLabel.Text = GetTodayRainText(data1);

                // Populate City 2 card
                City2NameLabel.Text = $"{city2.Name}, {city2.Country}";
                City2Icon.Source = DailyForecastItem.GetImageFile(data2.current.weather_code);
                City2TempLabel.Text = _viewModel.FormatTemp(data2.current.temperature_2m);
                City2ConditionLabel.Text = DailyForecastItem.GetDescription(data2.current.weather_code);
                City2FeelsLikeLabel.Text = "Feels like: " + _viewModel.FormatTemp(data2.current.apparent_temperature);
                City2WindLabel.Text = "Wind: " + _viewModel.FormatWind(data2.current.wind_speed_10m);
                City2HumidityLabel.Text = $"Humidity: {data2.current.relative_humidity_2m}%";
                City2RainLabel.Text = GetTodayRainText(data2);

                // Build summary
                double tempDiffC = data1.current.temperature_2m - data2.current.temperature_2m;
                string tempLine;
                if (Math.Abs(tempDiffC) < 0.1)
                {
                    tempLine = $"Both {city1.Name} and {city2.Name} have the same temperature.";
                }
                else
                {
                    string warmerCity = tempDiffC > 0 ? city1.Name : city2.Name;
                    string coolerCity = tempDiffC > 0 ? city2.Name : city1.Name;
                    double absDiff = Math.Abs(tempDiffC);
                    string diffFormatted = _viewModel.UseFahrenheit
                        ? $"{(absDiff * 9.0 / 5.0):F1} °F"
                        : $"{absDiff:F1} °C";
                    tempLine = $"{warmerCity} is warmer than {coolerCity} by {diffFormatted}.";
                }

                double windDiff = data1.current.wind_speed_10m - data2.current.wind_speed_10m;
                string windLine;
                if (Math.Abs(windDiff) < 0.5)
                {
                    windLine = "Wind speeds are very similar in both locations.";
                }
                else
                {
                    string windierCity = windDiff > 0 ? city1.Name : city2.Name;
                    windLine = $"{windierCity} is windier by {_viewModel.FormatWind(Math.Abs(windDiff))}.";
                }

                SummaryLabel.Text = $"{tempLine}\n{windLine}";
                SummaryBorder.IsVisible = true;
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
            }
        }

        private string GetTodayRainText(WeatherApiResponse data)
        {
            if (data.daily?.precipitation_probability_max != null && data.daily.precipitation_probability_max.Count > 0)
            {
                return $"Rain chance today: {data.daily.precipitation_probability_max[0]}%";
            }
            return "Rain chance today: --";
        }
    }
}