using System;
using System.Text;

using FluentValidation;

using MCart.Services.User.Data.AppDbContext;
using MCart.Services.User.Data.Entity;
using MCart.Services.User.Data.Interfaces;
using MCart.Services.User.Data.Repositories;
using MCart.Services.User.Data.UnitOfWork;
using MCart.Services.User.Services;
using MCart.Services.User.Services.Interfaces;
using MCart.Services.User.Services.Telemetry;
using MCart.Services.User.Shared.Constants;
using MCart.Services.User.Utils.Authentication;
using MCart.Services.User.Utils.Cache;
using MCart.Services.User.Utils.Identity;
using MCart.Services.User.Utils.Observability;
using MCart.Services.User.Utils.Validators;
using MCart.Services.User.Web.API.Middleware;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using Npgsql;

using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

ConfigurationManager configuration = builder.Configuration;

#region Add Observability
builder.Services.AddObservability(builder.Configuration,
                                    activitySources: [UserInstrumentation.ActivitySourceName],
                                    meterNames: [UserInstrumentation.MeterName]);

// Apply Custom Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
#endregion

#region DbContext
var customDbConnectionString = builder.Configuration.GetConnectionString("MCartUserConnection")
                                            ?? throw new InvalidOperationException("Connection string 'MCartUserConnection' not found.");
var dataSourceBuilder = new NpgsqlDataSourceBuilder(customDbConnectionString);
var buildedDataSource = dataSourceBuilder.Build();
builder.Services.AddDbContext<UserDbContext>(options =>
{
    options.UseNpgsql(buildedDataSource, opt =>
    {
        opt.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(30), errorCodesToAdd: null);
    });
}, ServiceLifetime.Scoped);
#endregion

#region Register Options
builder.Services.Configure<FacebookOptions>(builder.Configuration.GetSection(FacebookOptions.SectionName));
builder.Services.Configure<TwitterOptions>(builder.Configuration.GetSection(TwitterOptions.SectionName));
builder.Services.Configure<GoogleOptions>(builder.Configuration.GetSection(TwitterOptions.SectionName));
#endregion

#region Authentication Services
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
var jwtSettings = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings!.Issuer,
            ValidAudience = jwtSettings!.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings!.Secret)),
            ClockSkew = TimeSpan.Zero // Strict timing for high-security fashion platform
        };
    });
#endregion

#region Authorization Providers
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("CustomerPolicy", policy => policy.RequireRole("Customer", "Admin"));
});
#endregion

#region Register Services
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserSessionRepository, UserSessionRepository>();
builder.Services.AddScoped<IUserIdentityRepository, UserIdentityRepository>();
builder.Services.AddScoped<IUserAddressRepository, UserAddressRepository>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IPasswordHasher<ApplicationUser>, PasswordHasher<ApplicationUser>>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<UserInstrumentation>();
#endregion

#region Register Cache
builder.Services.Configure<RedisOptions>(builder.Configuration.GetSection(RedisOptions.SectionName));
var cacheSettings = builder.Configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>();
builder.Services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(cacheSettings!.ConnectionString));
builder.Services.AddScoped<ICacheService, CacheService>();
#endregion

builder.Services.AddControllers(options =>
{
    options.Conventions.Add(new GlobalRoutePrefixConvention("api/v1"));
    options.Filters.Add<ValidationFilter>();
});

builder.Services.AddHealthChecks();

#region Register FluentValidators
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<ForgotPasswordRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<UpdateUserProfileRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<AddressRequestValidator>();
#endregion

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_1;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
        options.RoutePrefix = "/users/swagger";
    });
}

var origin = configuration.GetValue<string>(Constants.OriginFrontendLinks)!.Split(",");
app.UseCors(builder =>
{
    builder.WithOrigins(origin);
    builder.AllowAnyHeader();
    builder.AllowAnyMethod();
    builder.AllowCredentials();
    builder.WithExposedHeaders("Authorization");
});

app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("users/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("users/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => true
});

#region Apply Migration
using (var scope = app.Services.CreateScope())
{
    UserDbContext dbContext = scope.ServiceProvider.GetRequiredService<UserDbContext>();
    dbContext.Database.Migrate();
}
#endregion

app.Run();
