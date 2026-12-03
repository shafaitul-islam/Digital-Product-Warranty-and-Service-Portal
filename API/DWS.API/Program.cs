// Purpose: Connects the Warranty API to the DWS database and business services.
using DWS.DataAccess.DependencyInjection;
using DWS.Facade.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Registers API controllers and the OpenAPI document.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Uses the same SQL Server database as the DWS web application.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found.");

builder.Services.AddDataAccessServices(connectionString);
builder.Services.AddFacadeServices();
builder.Services.AddAuthorization();

var app = builder.Build();

// Makes the API document available while developing.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
