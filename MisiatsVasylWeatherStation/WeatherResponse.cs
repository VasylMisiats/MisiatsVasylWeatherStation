using System.Text.Json.Serialization;

namespace MisiatsVasylWeatherStation
{
    // Главный объект ответа от Open-Meteo API
    public class WeatherApiResponse
    {
        public CurrentWeather current { get; set; }
        public DailyUnits daily { get; set; }

        // Время сохранения прогноза для кэширования
        public DateTime RetrievedAt { get; set; }
    }

    public class CurrentWeather
    {
        public double temperature_2m { get; set; }
        public int relative_humidity_2m { get; set; }
        public double apparent_temperature { get; set; }
        public double precipitation { get; set; }
        public int weather_code { get; set; }
        public double wind_speed_10m { get; set; }
    }

    public class DailyUnits
    {
        public List<string> time { get; set; } = new List<string>();
        public List<int> weather_code { get; set; } = new List<int>();
        public List<double> temperature_2m_max { get; set; } = new List<double>();
        public List<double> temperature_2m_min { get; set; } = new List<double>();
        public List<int> precipitation_probability_max { get; set; } = new List<int>();
    }

    // Один день прогноза для отображения в CollectionView
    public class DailyForecastItem
    {
        public string DateText { get; set; }
        public int WeatherCode { get; set; }
        public string TempDisplay { get; set; }
        public int RainProbability { get; set; }

        [JsonIgnore]
        public string ConditionText => GetDescription(WeatherCode);

        [JsonIgnore]
        public string WeatherImage => GetImageFile(WeatherCode);

        [JsonIgnore]
        public string RainDisplay => $"Rain chance: {RainProbability}%";

        // Перевод числового кода Open-Meteo в текст погоды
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
                    return "Cloudy";
            }
        }

        // Выбор картинки из Resources/Images по коду погоды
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
