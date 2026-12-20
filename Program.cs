using FlappyPlane.Backend;
using FlappyPlane.Backend.Services;
using FlappyPlane.Data;

var builder = WebApplication.CreateBuilder(args);

// Hosting services (Render, Railway ...) tell us which port to use in the PORT variable.
// On your own PC PORT is not set, so launchSettings.json (http://localhost:5000) is used as before.
string? hostPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(hostPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{hostPort}");
}

// The JSON files live in the /Data folder of the project.
string dataFolder = Path.Combine(builder.Environment.ContentRootPath, "Data");

// One shared copy of each class ("singleton") for the whole server.
// Repositories first, because the services need them.
builder.Services.AddSingleton(new PlayerRepository(dataFolder));
builder.Services.AddSingleton(new ScoreRepository(dataFolder));
builder.Services.AddSingleton(new MatchRepository(dataFolder));

builder.Services.AddSingleton<LeaderboardService>();
builder.Services.AddSingleton<HistoryService>();
builder.Services.AddSingleton<MatchService>();
builder.Services.AddSingleton<MatchmakingService>();
builder.Services.AddSingleton<GameNotifier>();

builder.Services.AddSignalR();

var app = builder.Build();

app.UseDefaultFiles();   // "/" serves wwwroot/index.html
app.UseStaticFiles();    // serves everything else inside wwwroot

app.MapApiEndpoints();                // all /api/... routes
app.MapHub<GameHub>("/gamehub");      // real-time SignalR connection

// The DSA Showcase page (the HTML file is added in Batch 4).
app.MapGet("/dsa-demo", (IWebHostEnvironment env) =>
{
    string file = Path.Combine(env.WebRootPath ?? "", "dsa-demo.html");
    return File.Exists(file)
        ? Results.File(file, "text/html")
        : Results.NotFound("The DSA Showcase page is added in Batch 4.");
});

app.Run();
