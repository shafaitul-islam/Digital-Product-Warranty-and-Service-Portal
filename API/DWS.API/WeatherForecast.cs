namespace DWS.API
{
    // Holds one sample weather result returned by the test API.
    public class WeatherForecast
    {
        // Date of the forecast.
        public DateOnly Date { get; set; }

        // Temperature in degrees Celsius.
        public int TemperatureC { get; set; }

        // Short text about the weather.
        public string? Summary { get; set; }

        // Converts Celsius to Fahrenheit.
        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
    }
}

{
    public class WeatherForecast
    {
        public DateOnly Date { get; set; }

        public int TemperatureC { get; set; }

        public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);

        public string? Summary { get; set; }
    }
}
