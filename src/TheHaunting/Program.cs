using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json.Serialization;
using QRCoder;
using TheHaunting;
using TheHaunting.Game;

const int MaxPhotoBytes = 2 * 1024 * 1024;
const int MaxDrawingBytes = 64 * 1024;

var dataFolder = Path.GetFullPath(Environment.GetEnvironmentVariable("HAUNTING_DATA")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TheHaunting"));
Directory.CreateDirectory(dataFolder);

switch (args.FirstOrDefault())
{
    case "fill-tv":
        TvDisplay.Fill(dataFolder);
        return;
    case "restore-tv":
        TvDisplay.Restore(dataFolder);
        return;
}

var publishedHere = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot"));
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = publishedHere ? AppContext.BaseDirectory : null
});

var port = int.Parse(Environment.GetEnvironmentVariable("HAUNTING_PORT") ?? "8080");
var address = Environment.GetEnvironmentVariable("HAUNTING_ADDRESS") ?? FindLanAddress();

builder.WebHost.ConfigureKestrel(options => options.ListenAnyIP(port));
builder.Services.AddSingleton(new GameSettings($"http://{address}:{port}", dataFolder));
builder.Services.AddSingleton(new ContentLibrary(Path.Combine(AppContext.BaseDirectory, "Content")));
builder.Services.AddSingleton<GameService>();
builder.Services.AddHostedService(services => services.GetRequiredService<GameService>());
builder.Services.AddSignalR(options => options.MaximumReceiveMessageSize = MaxDrawingBytes).AddJsonProtocol(options =>
    options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.MapGet("/", () => Results.Redirect("/play/"));
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
});
app.MapHub<GameHub>("/game");

app.MapGet("/qr.svg", (GameSettings settings) =>
{
    using var generator = new QRCodeGenerator();
    using var data = generator.CreateQrCode(settings.JoinUrl, QRCodeGenerator.ECCLevel.M);
    return Results.Text(new SvgQRCode(data).GetGraphic(10), "image/svg+xml");
});

app.MapPost("/photo", (HttpRequest request, GameService game) => ReceivePhoto(request, game.SavePhoto));
app.MapPost("/audition", (HttpRequest request, GameService game) => ReceivePhoto(request, game.SaveAudition));

static async Task<IResult> ReceivePhoto(HttpRequest request, Func<string, byte[], string?> save)
{
    if (request.ContentLength is null or > MaxPhotoBytes)
    {
        return Results.BadRequest("That photo is too big.");
    }
    using var buffer = new MemoryStream();
    await request.Body.CopyToAsync(buffer);
    var error = save(request.Headers["X-Player-Token"].ToString(), buffer.ToArray());
    return error == null ? Results.Ok() : Results.BadRequest(error);
}

app.MapGet("/photo/{playerId}", (string playerId, GameService game) =>
    game.HasPlayer(playerId) && File.Exists(game.PhotoPath(playerId))
        ? Results.File(game.PhotoPath(playerId), "image/jpeg")
        : Results.NotFound());

app.MapGet("/audition/{playerId}", (string playerId, GameService game) =>
    game.FindAudition(playerId) is { } path ? Results.File(path, "image/jpeg") : Results.NotFound());

app.Lifetime.ApplicationStarted.Register(() =>
{
    var game = app.Services.GetRequiredService<GameService>();
    Console.WriteLine($"TV:      http://localhost:{port}/tv/");
    Console.WriteLine($"Phones:  {game.JoinUrl}");
    Console.WriteLine($"Host:    {game.JoinUrl}/host/   PIN {game.HostPin}");
});

app.Run();

static string FindLanAddress()
{
    var candidates = NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .Select(n => n.GetIPProperties())
        .OrderByDescending(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
        .SelectMany(p => p.UnicastAddresses)
        .Select(a => a.Address)
        .Where(a => a.AddressFamily == AddressFamily.InterNetwork);
    return candidates.FirstOrDefault()?.ToString() ?? "localhost";
}
