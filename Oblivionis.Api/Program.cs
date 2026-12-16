using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Oblivionis.Api;

const int Port = 5080;

var builder = WebApplication.CreateBuilder(args);

// Azure App Service sets WEBSITE_SITE_NAME. There it picks the port itself, and only /home survives redeploys.
var inAzure = Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME") is not null;

var dataDir = Environment.GetEnvironmentVariable("OBLIVIONIS_DATA")
              ?? (inAzure ? "/home/data" : Path.Combine(builder.Environment.ContentRootPath, "data"));
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "oblivionis-lite.db");

builder.Services.AddDbContext<AppDb>(o => o.UseSqlite($"Data Source={dbPath}"));
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "oblivionis";
        o.ExpireTimeSpan = TimeSpan.FromDays(60);
        o.SlidingExpiration = true;
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();
if (!inAzure) builder.WebHost.UseUrls($"http://0.0.0.0:{Port}");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    db.Database.EnsureCreated();
    // EnsureCreated() does nothing on an existing database, so add tables introduced later by hand.
    db.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS "DeckAccesses" (
            "UserId" INTEGER NOT NULL,
            "DeckId" TEXT NOT NULL,
            "OnHome" INTEGER NOT NULL,
            CONSTRAINT "PK_DeckAccesses" PRIMARY KEY ("UserId", "DeckId"),
            CONSTRAINT "FK_DeckAccesses_Decks_DeckId" FOREIGN KEY ("DeckId") REFERENCES "Decks" ("Id") ON DELETE CASCADE,
            CONSTRAINT "FK_DeckAccesses_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
        );
        """);
    foreach (var sql in new[]
    {
        "ALTER TABLE \"Users\" ADD COLUMN \"NewPerDay\" INTEGER NOT NULL DEFAULT 50",
        "ALTER TABLE \"Users\" ADD COLUMN \"NewSince\" TEXT NULL"
    })
    {
        try { db.Database.ExecuteSqlRaw(sql); } catch (Microsoft.Data.Sqlite.SqliteException) { } // column already exists
    }
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

// ---------- accounts ----------
app.MapPost("/api/register", async (Creds c, AppDb db, HttpContext http) =>
{
    var name = (c.Username ?? "").Trim();
    var pw = c.Password ?? "";
    if (name.Length < 2 || pw.Length < 4)
        return Results.BadRequest(new { error = "Username needs 2+ characters and password 4+." });
    if (await db.Users.AnyAsync(u => u.Username == name))
        return Results.Conflict(new { error = "That username is already taken." });

    var (hash, salt) = Passwords.Hash(pw);
    var user = new User { Username = name, PasswordHash = hash, Salt = salt, CreatedAt = DateTime.Now };
    db.Users.Add(user);
    await db.SaveChangesAsync();
    await SignIn(http, user);
    return Results.Ok(new { username = user.Username });
});

app.MapPost("/api/login", async (Creds c, AppDb db, HttpContext http) =>
{
    var name = (c.Username ?? "").Trim();
    var user = await db.Users.FirstOrDefaultAsync(u => u.Username == name);
    if (user is null || !Passwords.Verify(c.Password ?? "", user.PasswordHash, user.Salt))
        return Results.BadRequest(new { error = "Wrong username or password." });
    await SignIn(http, user);
    return Results.Ok(new { username = user.Username });
});

app.MapPost("/api/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok();
});

app.MapGet("/api/me", async (ClaimsPrincipal u, AppDb db) =>
{
    var user = await db.Users.FindAsync(UserId(u));
    if (user is null) return Results.Unauthorized();
    return Results.Ok(new { username = user.Username, newPerDay = user.NewPerDay });
}).RequireAuthorization();

app.MapPost("/api/settings", async (SettingsReq r, ClaimsPrincipal u, AppDb db) =>
{
    var user = await db.Users.FindAsync(UserId(u));
    if (user is null) return Results.Unauthorized();
    user.NewPerDay = Math.Clamp(r.NewPerDay, 0, 9999);
    await db.SaveChangesAsync();
    return Results.Ok(new { newPerDay = user.NewPerDay });
}).RequireAuthorization();

// Start a fresh daily allowance of new cards right now instead of waiting for midnight.
app.MapPost("/api/new-reset", async (ClaimsPrincipal u, AppDb db) =>
{
    var user = await db.Users.FindAsync(UserId(u));
    if (user is null) return Results.Unauthorized();
    user.NewSince = DateTime.Now;
    await db.SaveChangesAsync();
    return Results.Ok();
}).RequireAuthorization();

// ---------- decks ----------
app.MapGet("/api/decks", async (ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    var today = Srs.Today();

    var homeIds = await db.DeckAccesses.Where(a => a.UserId == uid && a.OnHome).Select(a => a.DeckId).ToListAsync();
    var decks = await Accessible(db, uid)
        .Where(d => homeIds.Contains(d.Id))
        .Select(d => new { d.Id, d.Name, d.Group, d.Type, d.OwnerId, Total = d.Cards.Count })
        .ToListAsync();

    var states = await db.CardStates
        .Where(s => s.UserId == uid)
        .Join(db.Cards, s => s.CardId, c => c.Id, (s, c) => new { c.DeckId, s.Due, s.Mistake })
        .ToListAsync();
    var user = await db.Users.FindAsync(uid);
    var newToday = await NewToday(db, uid);

    return Results.Ok(decks.Select(d =>
    {
        var st = states.Where(x => x.DeckId == d.Id).ToList();
        var fresh = d.Total - st.Count;
        return new
        {
            id = d.Id,
            name = d.Name,
            group = d.OwnerId == null ? d.Group : d.OwnerId == uid ? "My decks" : "Shared with me",
            type = d.Type,
            mine = d.OwnerId == uid,
            total = d.Total,
            fresh,
            newLeft = Math.Min(fresh, Math.Max(0, user!.NewPerDay - newToday.GetValueOrDefault(d.Id))),
            due = st.Count(x => string.CompareOrdinal(x.Due, today) <= 0),
            wrong = st.Count(x => x.Mistake)
        };
    }));
}).RequireAuthorization();

// Every deck this user may use: built-in, own, and shared with them.
app.MapGet("/api/library", async (ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    var access = await db.DeckAccesses.Where(a => a.UserId == uid).ToDictionaryAsync(a => a.DeckId, a => a.OnHome);
    var decks = await Accessible(db, uid)
        .Select(d => new { d.Id, d.Name, d.Group, d.Type, d.OwnerId, Total = d.Cards.Count })
        .ToListAsync();
    var ownerIds = decks.Where(d => d.OwnerId != null).Select(d => d.OwnerId!.Value).Distinct().ToList();
    var owners = await db.Users.Where(x => ownerIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Username);

    return Results.Ok(decks.Select(d => new
    {
        id = d.Id,
        name = d.Name,
        type = d.Type,
        total = d.Total,
        section = d.OwnerId == null ? "Built-in" : d.OwnerId == uid ? "My decks" : "Shared with me",
        group = d.Group,
        owner = d.OwnerId == null ? "" : owners.GetValueOrDefault(d.OwnerId.Value, ""),
        mine = d.OwnerId == uid,
        onHome = access.GetValueOrDefault(d.Id, false)
    }));
}).RequireAuthorization();

app.MapPost("/api/decks/{id}/home", async (string id, HomeReq r, ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    if (!await Accessible(db, uid).AnyAsync(d => d.Id == id)) return Results.NotFound();
    var a = await db.DeckAccesses.FindAsync(uid, id);
    if (a is null) db.DeckAccesses.Add(new DeckAccess { UserId = uid, DeckId = id, OnHome = r.On });
    else a.OnHome = r.On;
    await db.SaveChangesAsync();
    return Results.Ok();
}).RequireAuthorization();

app.MapPost("/api/decks/{id}/share", async (string id, ShareReq r, ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    var deck = await db.Decks.FirstOrDefaultAsync(d => d.Id == id && d.OwnerId == uid);
    if (deck is null) return Results.BadRequest(new { error = "You can only share decks you imported." });
    var name = (r.Username ?? "").Trim();
    var target = await db.Users.FirstOrDefaultAsync(x => x.Username == name);
    if (target is null) return Results.BadRequest(new { error = $"No user named \"{name}\"." });
    if (target.Id == uid) return Results.BadRequest(new { error = "That's you." });
    if (await db.DeckAccesses.FindAsync(target.Id, id) is null)
    {
        db.DeckAccesses.Add(new DeckAccess { UserId = target.Id, DeckId = id, OnHome = false });
        await db.SaveChangesAsync();
    }
    return Results.Ok(new { shared = target.Username });
}).RequireAuthorization();

app.MapGet("/api/decks/{id}", async (string id, ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    var deck = await Accessible(db, uid).FirstOrDefaultAsync(d => d.Id == id);
    if (deck is null) return Results.NotFound();

    var cards = await db.Cards.Where(c => c.DeckId == id).OrderBy(c => c.Order).ToListAsync();
    var ids = cards.Select(c => c.Id).ToList();
    var states = await db.CardStates.Where(s => s.UserId == uid && ids.Contains(s.CardId)).ToListAsync();
    var newToday = (await NewToday(db, uid)).GetValueOrDefault(deck.Id);

    return Results.Ok(new
    {
        deck = new { newToday, id = deck.Id, name = deck.Name, type = deck.Type, mine = deck.OwnerId == uid },
        cards = cards.Select(c => new
        {
            id = c.Id,
            tag = c.Tag,
            q = c.Question,
            o = JsonSerializer.Deserialize<List<string>>(c.OptionsJson),
            a = JsonSerializer.Deserialize<List<int>>(c.AnswerJson),
            ex = JsonSerializer.Deserialize<List<string>>(c.ExplanationsJson),
            kp = c.KeyPoint,
            front = c.Front,
            back = c.Back,
            note = c.Note
        }),
        progress = states.ToDictionary(s => s.CardId.ToString(), StateDto)
    });
}).RequireAuthorization();

app.MapPost("/api/review", async (ReviewReq r, ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    if (r.Grade is not (1 or 3 or 4 or 5)) return Results.BadRequest(new { error = "Bad grade." });

    var card = await db.Cards.FirstOrDefaultAsync(c => c.Id == r.CardId);
    if (card is null) return Results.NotFound();
    if (!await Accessible(db, uid).AnyAsync(d => d.Id == card.DeckId)) return Results.NotFound();

    var state = await db.CardStates.FindAsync(uid, r.CardId);
    if (state is null)
    {
        state = new CardState { UserId = uid, CardId = r.CardId };
        db.CardStates.Add(state);
    }

    var now = DateTime.Now;
    Srs.Apply(state, r.Grade, now);
    db.ReviewLogs.Add(new ReviewLog
    {
        UserId = uid, CardId = r.CardId, Grade = r.Grade, IntervalAfter = state.Interval, ReviewedAt = now
    });
    await db.SaveChangesAsync();
    return Results.Ok(StateDto(state));
}).RequireAuthorization();

app.MapPost("/api/decks/{id}/reset", async (string id, ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    var cardIds = db.Cards.Where(c => c.DeckId == id).Select(c => c.Id);
    await db.CardStates.Where(s => s.UserId == uid && cardIds.Contains(s.CardId)).ExecuteDeleteAsync();
    return Results.Ok();
}).RequireAuthorization();

app.MapDelete("/api/decks/{id}", async (string id, ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    var n = await db.Decks.Where(d => d.Id == id && d.OwnerId == uid).ExecuteDeleteAsync();
    return n == 0 ? Results.NotFound() : Results.Ok();
}).RequireAuthorization();

app.MapPost("/api/import", async (ImportReq r, ClaimsPrincipal u, AppDb db) =>
{
    var uid = UserId(u);
    var cards = r.Cards ?? new();
    if (cards.Count == 0) return Results.BadRequest(new { error = "No cards to import." });

    var deck = new Deck
    {
        Id = "u" + Guid.NewGuid().ToString("N")[..12],
        Name = string.IsNullOrWhiteSpace(r.Name) ? "Imported deck" : r.Name.Trim(),
        Group = "My decks",
        Type = r.Type == "card" ? "card" : "mcq",
        OwnerId = uid
    };
    int order = 0;
    foreach (var c in cards)
        deck.Cards.Add(CardFactory.ToCard($"imp-{order}", order++, c.Tag, c.Q, c.O, c.A, c.Ex, c.Kp, c.Front, c.Back, c.Note));
    db.Decks.Add(deck);
    db.DeckAccesses.Add(new DeckAccess { UserId = uid, DeckId = deck.Id, OnHome = true });
    await db.SaveChangesAsync();
    return Results.Ok(new { id = deck.Id, count = cards.Count });
}).RequireAuthorization();

// ---------- startup message ----------
app.Lifetime.ApplicationStarted.Register(() =>
{
    if (inAzure) return;
    Console.WriteLine();
    Console.WriteLine("Oblivionis API is running. Keep this window open.");
    Console.WriteLine($"  On this computer:  http://localhost:{Port}");
    foreach (var ip in LanAddresses())
        Console.WriteLine($"  On your phone (same Wi-Fi):  http://{ip}:{Port}");
    Console.WriteLine($"  Data file: {dbPath}");
    Console.WriteLine("Press Ctrl+C to stop.");
    try { Process.Start(new ProcessStartInfo($"http://localhost:{Port}") { UseShellExecute = true }); } catch { }
});

app.Run();

// ---------- helpers ----------
static IQueryable<Deck> Accessible(AppDb db, int uid) =>
    db.Decks.Where(d => d.OwnerId == null || d.OwnerId == uid
                        || db.DeckAccesses.Any(a => a.UserId == uid && a.DeckId == d.Id));

// New cards introduced per deck since midnight (or since the user's last reset): cards whose first review is after that point.
static async Task<Dictionary<string, int>> NewToday(AppDb db, int uid)
{
    var user = await db.Users.FindAsync(uid);
    var since = DateTime.Today;
    if (user?.NewSince is DateTime r && r > since) since = r;
    var logs = await db.ReviewLogs
        .Where(l => l.UserId == uid)
        .Join(db.Cards, l => l.CardId, c => c.Id, (l, c) => new { l.CardId, c.DeckId, l.ReviewedAt })
        .ToListAsync();
    return logs
        .GroupBy(l => l.CardId)
        .Where(g => g.Min(l => l.ReviewedAt) >= since)
        .GroupBy(g => g.First().DeckId)
        .ToDictionary(g => g.Key, g => g.Count());
}

static int UserId(ClaimsPrincipal u) => int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);

static async Task SignIn(HttpContext http, User user)
{
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username)
    };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
        new AuthenticationProperties { IsPersistent = true });
}

static object StateDto(CardState s) => new
{
    r = s.Reps, i = s.Interval, e = s.Ease, l = s.Lapses, c = s.Correct, w = s.Wrong, d = s.Due, x = s.Mistake ? 1 : 0
};

static IEnumerable<string> LanAddresses() =>
    NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(n => n.GetIPProperties().UnicastAddresses)
        .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
        .Select(a => a.Address.ToString())
        .Distinct();

record SettingsReq(int NewPerDay);
record Creds(string? Username, string? Password);
record ReviewReq(int CardId, int Grade);
record ImportCard(string? Tag, string? Q, List<string>? O, List<int>? A, List<string>? Ex, string? Kp,
                  string? Front, string? Back, string? Note);
record HomeReq(bool On);
record ShareReq(string? Username);
record ImportReq(string? Name, string? Type, List<ImportCard>? Cards);
