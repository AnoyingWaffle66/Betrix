using AdminService;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
JwtSecurityTokenHandler.DefaultOutboundClaimTypeMap.Clear();

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();
var config = builder.Configuration;

builder.Services.AddOpenApi();

string connectionString = $"Server={config["DATABASE_SERVER"]};Database={config["DATABASE_NAME"]};USER ID={config["DATABASE_USER"]};Password={config["DATABASE_PASSWORD"]};AllowPublicKeyRetrieval=True;SslMode=none";

builder.Services.AddDbContext<UserDBContext>(options =>
    options.UseMySQL(connectionString)
);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

builder.Services.AddAutoMapper(typeof(Program));

builder.Services.AddHealthChecks();

builder.Services.AddSingleton<MongoDBCRUDController>();
builder.Services.AddSingleton<RedisCRUDController>();
builder.Services.AddSingleton<MessageProducer>();


builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNginX", policy =>
    {
        policy.WithOrigins("http://localhost:80", "http://localhost:8080")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowAnyOrigin();
    });
});

// JWT Auth
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {

        ValidIssuer = config["JWT_ISSUER"],
        ValidAudience = config["JWT_AUDIENCE"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["JWT_KEY"]!)),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        ValidateIssuerSigningKey = true,
        RoleClaimType = "role",
        NameClaimType = "sub"

    };
    o.MapInboundClaims = false;

});
builder.Services.AddAuthorization();


var app = builder.Build();
app.UseCors("AllowNginX");

app.UseAuthentication();
app.UseAuthorization();


app.MapControllers();

app.MapHealthChecks("/health");

app.Run();;
