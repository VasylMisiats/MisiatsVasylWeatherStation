using System.Text.Json.Serialization;

namespace WeatherStation
{
    // Stores the details and coordinates for one location
    public class LocationItem
    {
        public string Name { get; set; }
        public string Country { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public bool IsFavourite { get; set; }
        public string CustomImagePath { get; set; }

        // Shows "(Fav)" next to favourite cities in the Picker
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
