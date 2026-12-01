// Purpose: Contains code used by the DWS application.
namespace DWS.API
{
    // Holds one sample weather result returned by the test API.
    public class WeatherForecast
    {
        // Stores the date of the forecast.
        public DateOnly Date { get; set; }

        // Stores the temperature in degrees Celsius.
        public int TemperatureC { get; set; }

        // Converts Celsius to Fahrenheit.
        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);

        // Stores a short weather description.
        public string? Summary { get; set; }
    }
}
