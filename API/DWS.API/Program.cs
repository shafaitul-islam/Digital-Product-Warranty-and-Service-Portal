// Creates the settings and services for the API.
var builder = WebApplication.CreateBuilder(args);

// Adds the services that API controllers need.

// Allows the API to use controller classes.\nbuilder.Services.AddControllers();
// Adds OpenAPI support to describe and test API routes.
builder.Services.AddOpenApi();

// Builds the API with the services above.\nvar app = builder.Build();

// Sets the steps used to handle each web request.
// Shows the OpenAPI page only while developing.\nif (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Sends web traffic through a secure HTTPS connection.\napp.UseHttpsRedirection();

// Checks access rules before a request reaches a controller.\napp.UseAuthorization();

// Connects API routes to their controller actions.\napp.MapControllers();

// Starts the API server.\napp.Run();
