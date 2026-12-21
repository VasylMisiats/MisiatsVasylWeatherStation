using System.Text.Json.Serialization;

namespace MisiatsVasylWeatherStation
{
    // Stores info for a single city and gets saved to locations.json
    public class LocationItem
    {
        // Initialized to empty strings to avoid nullable compiler warnings
        public string Name { get; set; } = "";
        public string Country { get; set; } = "";

        // Coordinates passed into the Open-Meteo API request URL
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        // User-saved state: favourite flag and local path to a custom city photo
        public bool IsFavourite { get; set; }
        public string CustomImagePath { get; set; } = "";

        // Formatted text shown in the city Picker; not saved to JSON because it is generated on the fly
        [JsonIgnore]
        public string DisplayName
        {
            get
            {
                if (IsFavourite)
                {
                    return Name + ", " + Country + " (Fav)";
                }
                return Name + ", " + Country;
            }
        }
    }
}