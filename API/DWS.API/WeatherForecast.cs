// Purpose: Contains code used by the DWS application.
namespace DWS.API
{
    // Defines the WeatherForecast type.
    public class WeatherForecast
    {
        // Stores the date.
        public DateOnly Date { get; set; }

        // Stores the temperature c.
        public int TemperatureC { get; set; }

        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);

        // Stores the summary.
        public string? Summary { get; set; }
    }
}
