using PlacementGameService;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.ObjectModel;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();
var config = builder.Configuration;

builder.Services.AddOpenApi();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });
    
builder.Services.AddAutoMapper(typeof(Program));

builder.Services.AddHealthChecks();
builder.Services.AddHostedService<RegistryController>();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi("/schema");

app.MapControllers();

app.MapHealthChecks("/health");

app.Run();
