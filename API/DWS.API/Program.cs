// Creates the settings and services for the API.
var builder = WebApplication.CreateBuilder(args);

// Adds the services that API controllers need.

// Allows the API to use controller classes.
builder.Services.AddControllers();
// Adds OpenAPI support to describe and test API routes.
builder.Services.AddOpenApi();

// Builds the API with the services above.
var app = builder.Build();

// Sets the steps used to handle each web request.
// Shows the OpenAPI page only while developing.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Sends web traffic through a secure HTTPS connection.
app.UseHttpsRedirection();

// Checks access rules before a request reaches a controller.
app.UseAuthorization();

// Connects API routes to their controller actions.
app.MapControllers();

// Starts the API server.
app.Run();
