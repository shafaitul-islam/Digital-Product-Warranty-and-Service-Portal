using Microsoft.AspNetCore.Mvc;

// Sample API controller created with the ASP.NET Core template.
namespace DWS.API.Controllers
{
    // Enables common API features such as model checks.\n    [ApiController]
    // Uses the controller name as the API route.\n    [Route("[controller]")]
    // Returns sample weather data for testing the API.\n    public class WeatherForecastController : ControllerBase
    {
        // Sample weather labels used in the response.\n        private static readonly string[] Summaries =
        [
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        ];

        // Handles GET requests and returns five sample forecasts.\n        [HttpGet(Name = "GetWeatherForecast")]
        public IEnumerable<WeatherForecast> Get()
        {
            // Builds one forecast for each of the next five days.\n            return Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                // Picks a sample temperature in Celsius.\n                TemperatureC = Random.Shared.Next(-20, 55),
                // Picks one sample weather label.\n                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }
    }
}
