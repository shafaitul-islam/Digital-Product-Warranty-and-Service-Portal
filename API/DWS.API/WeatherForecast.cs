namespace DWS.API
{
    // Holds one sample weather result returned by the test API.
    public class WeatherForecast
    {
        // Date of the forecast.
        public DateOnly Date { get; set; }

        // Temperature in degrees Celsius.
        public int TemperatureC { get; set; }

        // Temperature in degrees Fahrenheit.
        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);

        // Short text about the weather.
        public string? Summary { get; set; }
    }
}
