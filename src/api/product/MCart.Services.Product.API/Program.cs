using System;
using System.Text;

using MCart.Services.Product.Data.AppDbContext;
using MCart.Services.Product.Data.Indexes;
using MCart.Services.Product.Data.Interfaces;
using MCart.Services.Product.Data.Repositories;
using MCart.Services.Product.Data.UnitOfWork;
using MCart.Services.Product.Services;
using MCart.Services.Product.Services.Interfaces;
using MCart.Services.Product.Services.Telemetry;
using MCart.Services.Product.Shared.Constants;
using MCart.Services.Product.Utils.Cache;
using MCart.Services.Product.Shared.Identity;
using MCart.Services.Product.Shared.Mongo;
using MCart.Services.Product.Utils.Observability;
using MCart.Services.Product.Web.API.Middleware;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using MongoDB.Driver;

using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

ConfigurationManager configuration = builder.Configuration;

#region Add Observability
builder.Services.AddObservability(builder.Configuration,
                                    activitySources: [ProductInstrumentation.ActivitySourceName],
                                    meterNames: [ProductInstrumentation.MeterName]);

// Apply Custom Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
#endregion

#region DbContext
builder.Services.AddOptions<MongoOptions>()
                .Bind(builder.Configuration.GetSection(MongoOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var options = sp.GetRequiredService<IOptions<MongoOptions>>().Value;
    return new MongoClient(options.ConnectionString);
});
#endregion

#region Register Options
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
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<SeederService>();
builder.Services.AddScoped<IIndexInitializer, MongoIndexInitializer>();
builder.Services.AddScoped<ProductDbContext>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<ProductInstrumentation>();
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

builder.Services.AddHealthChecks()
                .AddMongoDb(
                    sp => sp.GetRequiredService<IMongoClient>(),
                    name: "mongodb",
                    tags: ["ready"],
                    timeout: TimeSpan.FromSeconds(3)
                );

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_1;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<IIndexInitializer>();
    // We run it as a synchronous block during startup to ensure safety
    await initializer.InitializeIndexesAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
        options.RoutePrefix = "/products/swagger";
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
app.MapHealthChecks("products/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("products/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

#region Apply Migration
using (var scope = app.Services.CreateScope())
{
    var indexInitializer = scope.ServiceProvider.GetRequiredService<IIndexInitializer>();
    indexInitializer.InitializeIndexesAsync().GetAwaiter().GetResult();

    var seeder = scope.ServiceProvider.GetRequiredService<SeederService>();
    seeder.SeedFromCsvAsync("Dataset/ProductDataset.csv").GetAwaiter().GetResult();
}
#endregion

app.Run();
