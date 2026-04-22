using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BusinessLogic;
using BusinessLogic.Services.AssignmentService;
using DataAccess;
using LMS_StudyHub;
using LMS_StudyHub.Auth;
using FluentMigrator.Runner;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = BusinessLogic.Options.AssignmentStorageOptions.DefaultMaxUploadBytes);

builder.Configuration.AddJsonFile("appsettings.Secrets.json", optional: true, reloadOnChange: true);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddSingleton<IContentRootPathAccessor, ContentRootPathAccessor>();
builder.Services.AddBusinessLogic(builder.Configuration);

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
        {
            var key = Encoding.UTF8.GetBytes(builder.Configuration["JWT:SecretKey"]);

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = builder.Configuration["JWT:Issuer"],
                ValidAudience = builder.Configuration["JWT:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(key),
            };

            options.Events = new JwtBearerEvents
            {
                OnAuthenticationFailed = context =>
                {
                    var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
                    if (JwtBearerIgnoreFailedAuth(context.HttpContext, configuration))
                        context.NoResult();
                    return Task.CompletedTask;
                },
                OnChallenge = context =>
                {
                    var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
                    if (JwtBearerIgnoreFailedAuth(context.HttpContext, configuration))
                        context.HandleResponse();
                    return Task.CompletedTask;
                },
            };
        }
    );

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

{
    using var scope = app.Services.CreateScope();
    var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

    try 
    {
        runner.MigrateUp();
        Console.WriteLine("Database migrated successfully.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error running migrations: {ex.Message}");
        throw; 
    }
}

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseMiddleware<ExpiredJwtForCourseCreateMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();

static bool JwtBearerIgnoreFailedAuth(HttpContext http, IConfiguration configuration)
{
    var endpoint = http.GetEndpoint();
    if (endpoint?.Metadata.GetMetadata<IAllowAnonymous>() != null)
        return true;

    if (ExpiredJwtCourseApiPaths.IsPostCreate(http))
        return true;

    if (configuration.GetValue("LMS:AllowExpiredJwtForCourseCreate", false) &&
        ExpiredJwtCourseApiPaths.IsExpiredJwtReadPath(http))
        return true;

    return false;
}