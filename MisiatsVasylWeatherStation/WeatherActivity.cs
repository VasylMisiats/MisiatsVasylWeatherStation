using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace MisiatsVasylWeatherStation
{
    public class WeatherActivity : INotifyPropertyChanged
    {
        private string _forecastSummary = "Loading forecast...";
        private string _forecastIcon = "cloudy.png";
        private string _warningText = "";
        private Color _warningColor = Colors.Gray;

        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = "";
        public string CityName { get; set; } = "Dublin";
        public DateTime Date { get; set; } = DateTime.Today.AddDays(1);
        public string Category { get; set; } = "Outdoor";
        public string Notes { get; set; } = "";

        [JsonIgnore]
        public string DateDisplay => Date.ToString("ddd, dd MMM yyyy");

        [JsonIgnore]
        public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);

        [JsonIgnore]
        public string ForecastSummary
        {
            get => _forecastSummary;
            set { _forecastSummary = value; OnPropertyChanged(); }
        }

        [JsonIgnore]
        public string ForecastIcon
        {
            get => _forecastIcon;
            set { _forecastIcon = value; OnPropertyChanged(); }
        }

        [JsonIgnore]
        public string WarningText
        {
            get => _warningText;
            set
            {
                _warningText = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasWarningText));
            }
        }

        [JsonIgnore]
        public bool HasWarningText => !string.IsNullOrWhiteSpace(WarningText);

        [JsonIgnore]
        public Color WarningColor
        {
            get => _warningColor;
            set { _warningColor = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}