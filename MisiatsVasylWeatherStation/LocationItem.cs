using System.Text.Json.Serialization;

namespace MisiatsVasylWeatherStation
{
    public class LocationItem
    {
        public string Name { get; set; }
        public string Country { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public bool IsFavourite { get; set; }
        public string CustomImagePath { get; set; }

        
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
