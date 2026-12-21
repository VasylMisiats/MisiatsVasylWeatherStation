using System.Text.Json.Serialization;

namespace MisiatsVasylWeatherStation
{
    // Main container that matches the JSON returned by the Open-Meteo API
    public class WeatherApiResponse
    {
        // Nullable so the app won't crash if the API leaves a section out
        public CurrentWeather? current { get; set; }
        public DailyUnits? daily { get; set; }

        // Added by the app (not from the API) to track when we cached this forecast
        public DateTime RetrievedAt { get; set; }
    }

    // Current weather fields — property names match Open-Meteo JSON keys exactly
    public class CurrentWeather
    {
        public double temperature_2m { get; set; }
        public int relative_humidity_2m { get; set; }
        public double apparent_temperature { get; set; }
        public double precipitation { get; set; }
        public int weather_code { get; set; }
        public double wind_speed_10m { get; set; }
    }

    // 7-day forecast arrays returned by Open-Meteo (initialized to avoid null errors)
    public class DailyUnits
    {
        public List<string> time { get; set; } = new List<string>();
        public List<int> weather_code { get; set; } = new List<int>();
        public List<double> temperature_2m_max { get; set; } = new List<double>();
        public List<double> temperature_2m_min { get; set; } = new List<double>();
        public List<int> precipitation_probability_max { get; set; } = new List<int>();
    }

    // Represents one row in the 7-day forecast CollectionView
    public class DailyForecastItem
    {
        public string DateText { get; set; } = "";
        public int WeatherCode { get; set; }
        public string TempDisplay { get; set; } = "";
        public int RainProbability { get; set; }

        // Computed properties for the UI — ignored during JSON serialization
        [JsonIgnore]
        public string ConditionText => GetDescription(WeatherCode);

        [JsonIgnore]
        public string WeatherImage => GetImageFile(WeatherCode);

        [JsonIgnore]
        public string RainDisplay => $"Rain chance: {RainProbability}%";

        // Converts Open-Meteo WMO weather codes into human-readable text
        // Static so it can be reused from ViewModel, ComparePage, and ActivitiesPage
        public static string GetDescription(int code)
        {
            switch (code)
            {
                case 0:
                    return "Clear sky";
                case 1:
                case 2:
                    return "Partly cloudy";
                case 3:
                    return "Overcast";
                case 45:
                case 48:
                    return "Fog";
                case 51:
                case 53:
                case 55:
                    return "Drizzle";
                case 61:
                case 63:
                case 65:
                case 80:
                case 81:
                case 82:
                    return "Rain";
                case 71:
                case 73:
                case 75:
                    return "Snow";
                case 95:
                case 96:
                case 99:
                    return "Thunderstorm";
                default:
                    // Fallback in case the API returns an unexpected code
                    return "Cloudy";
            }
        }

        // Picks the matching icon file from Resources/Images based on the weather code
        public static string GetImageFile(int code)
        {
            switch (code)
            {
                case 0:
                    return "sunny.png";
                case 1:
                case 2:
                case 3:
                case 45:
                case 48:
                    return "cloudy.png";
                case 51:
                case 53:
                case 55:
                case 61:
                case 63:
                case 65:
                case 80:
                case 81:
                case 82:
                    return "rain.png";
                case 71:
                case 73:
                case 75:
                    return "snow.png";
                case 95:
                case 96:
                case 99:
                    return "storm.png";
                default:
                    return "cloudy.png";
            }
        }
    }
}