using Microsoft.EntityFrameworkCore;
using ParkingGarage.Api;
using ParkingGarage.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<GarageOptions>()
    .Bind(builder.Configuration.GetSection(GarageOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddDbContext<ParkingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run();
