using Microsoft.EntityFrameworkCore;
using SetlistMaker.Api.Data;
using SetlistMaker.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=1520;Database=ydoll_setlist;Username=ydoll;Password=ydoll_dev_password";

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendDev", policy =>
        policy.WithOrigins("http://localhost:3520", "http://127.0.0.1:3520")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseCors("FrontendDev");
}

var api = app.MapGroup("/api");
api.MapHealthEndpoints();
api.MapSongEndpoints();
api.MapSettingEndpoints();
api.MapSetlistEndpoints();

app.Run();

public partial class Program;
