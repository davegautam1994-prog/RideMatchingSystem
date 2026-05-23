using Microsoft.EntityFrameworkCore;
using RideMatchingSystem.Core.Entities;
using RideMatchingSystem.Core.Interfaces;
using RideMatchingSystem.Infrastructure.Data;
using RideMatchingSystem.Infrastructure.Repositories;
using RideMatchingSystem.Services.Background;
using RideMatchingSystem.Services.Matching;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Ride Matching System API", Version = "v1" });
});

// Database configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
           .EnableSensitiveDataLogging()
           .EnableDetailedErrors());

// Repository registration
builder.Services.AddScoped<IDriverRepository, DriverRepository>();
builder.Services.AddScoped<IRiderRepository, RiderRepository>();
builder.Services.AddScoped<IRideRepository, RideRepository>();
//builder.Services.AddScoped<IRepository<Driver>, Repository<Driver>>();
//builder.Services.AddScoped<IRepository<Rider>, Repository<Rider>>();
//builder.Services.AddScoped<IRepository<Ride>, Repository<Ride>>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));


// Service registration
builder.Services.AddScoped<IRideMatchingService, RideMatchingService>();

// Background services
builder.Services.AddHostedService<RideSearchBackgroundService>();
builder.Services.AddSingleton<RideSearchBackgroundService>();

// Caching
builder.Services.AddMemoryCache();

// Response caching
builder.Services.AddResponseCaching();

// Health checks
builder.Services.AddHealthChecks();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseResponseCaching();

app.UseRouting();

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

// Ensure database is created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        dbContext.Database.EnsureCreated();
        Console.WriteLine("Database created successfully");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database creation failed: {ex.Message}");
    }
}

app.Run();
