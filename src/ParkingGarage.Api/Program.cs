using Microsoft.EntityFrameworkCore;
using ParkingGarage.Api;
using ParkingGarage.Api.Data;
using ParkingGarage.Api.Endpoints;
using ParkingGarage.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<GarageOptions>()
    .Bind(builder.Configuration.GetSection(GarageOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddDbContext<ParkingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<GarageService>();

// All errors, also the ones the endpoints never see, are returned as ProblemDetails.
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

// Create or update the database schema on startup (simple for docker compose).
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<ParkingDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

// OpenAPI and Swagger UI in all environments: this is a demo app.
app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Parking Garage API"));

// The built frontend (wwwroot, filled by the Docker build).
app.UseStaticFiles();

app.MapGarageEndpoints();

// Any other route gets the frontend's page.
app.MapFallbackToFile("index.html");

app.Run();
