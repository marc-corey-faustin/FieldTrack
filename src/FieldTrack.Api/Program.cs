using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using FieldTrack.Api.Auth;
using FieldTrack.Api.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    // Send and accept statuses as text ("Open") instead of numbers (0).
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<FieldTrackDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("FieldTrack"),
        // SQL Server can take a few seconds to accept connections after its container starts.
        sql => sql.EnableRetryOnFailure()));

// Login tokens. The signing key comes from config (Jwt:Key) and is never stored in the repo.
// In Development, if no key is set, a random one is made at startup, so tokens stop working after a restart.
var jwtKey = builder.Configuration["Jwt:Key"];
byte[] keyBytes;
if (!string.IsNullOrEmpty(jwtKey))
    keyBytes = Encoding.UTF8.GetBytes(jwtKey);
else if (builder.Environment.IsDevelopment())
    keyBytes = RandomNumberGenerator.GetBytes(32);
else
    throw new InvalidOperationException("Set Jwt:Key (at least 32 characters) before running outside Development.");
if (keyBytes.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");

var jwtSettings = new JwtSettings(
    Issuer: builder.Configuration["Jwt:Issuer"] ?? "FieldTrack",
    Audience: builder.Configuration["Jwt:Audience"] ?? "FieldTrack",
    Key: new SymmetricSecurityKey(keyBytes),
    Lifetime: TimeSpan.FromMinutes(60));
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddSingleton<TokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = jwtSettings.Key
    });
builder.Services.AddAuthorization();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    // Adds the "Authorize" button to Swagger so you can paste in a token.
    document.Components ??= new OpenApiComponents();
    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
    document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };
    document.Security ??= [];
    document.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] });
    return Task.CompletedTask;
}));

var app = builder.Build();

// Create or update the database to the latest migration on startup.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<FieldTrackDbContext>().Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "FieldTrack"));
}

// In Development the app runs on plain http, so only redirect to https elsewhere.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Lets the test project start the app with WebApplicationFactory<Program>.
public partial class Program;
