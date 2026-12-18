using Microsoft.EntityFrameworkCore;
using Data;
using Services.TokenJWT;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using NATS.Client.Hosting;
using Services.Matchmake;
using NATS.Client.Serializers.Json;
using Services;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddControllers();
builder.Services.AddNats(configureOpts: opts => opts with
{
    Url = builder.Configuration["NatsSettings:Url"] ?? "nats://localhost:4222",
    SerializerRegistry = NatsJsonSerializerRegistry.Default
});

builder.Services.AddMemoryCache();

builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddHostedService<MatchReadyNatsListener>();
builder.Services.AddHostedService<MatchCreatedNatsListener>();

builder.Services.AddSingleton<FactService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Secret"]!)),

            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],

            ValidateAudience = true,
            ValidAudience = builder.Configuration["JwtSettings:Audience"],

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    const int maxAttempts = 15;

    for(var attempt = 1; ; attempt++)
    {
        try
        {
            db.Database.Migrate();
            app.Logger.LogInformation("Migration applyed");
            break;
        }
        catch(Exception ex) when (attempt < maxAttempts)
        {
            app.Logger.LogWarning(ex, "Db not ready yet. (attemps: {attempt} / {maxAttempts}), wait 2 secound..", attempt, maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }
}


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Master Server is running!");

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapControllers();

app.Run();