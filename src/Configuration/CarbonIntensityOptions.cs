using System.ComponentModel.DataAnnotations;

namespace GreenCharge.API.Configuration
{
    public class CarbonIntensityOptions
    {
        public const string SectionName = "CarbonIntensity";

        [Required, Url]
        public string BaseUrl { get; init; } = string.Empty;
    }
}
