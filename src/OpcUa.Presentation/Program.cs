using Microsoft.OpenApi.Models;
using Serilog;
using OpcUa.Application.Configuration;
using OpcUa.Application.Interfaces;
using OpcUa.Application.Services;
using OpcUa.Infrastructure.OPC;
using OpcUa.Infrastructure.Persistence;
using Opc.Ua;

var builder = WebApplication.CreateBuilder(args);

//just loging
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}"
    )
    .CreateLogger();

builder.Host.UseSerilog();


// getting configuring 
var config = builder.Configuration;

var hierarchy = ConfigurationLoader.LoadHierarchy(config);
var opcUaConfig = ConfigurationLoader.LoadOpcUa(config);
// var influxDbConfig = ConfigurationLoader.LoadInfluxDb(config);


// getting polling and pubsub config
var pollingConfig =
    config.GetSection("Polling").Get<PollingConfig>() ?? new PollingConfig();

var pubSubConfig =
    config.GetSection("PubSub").Get<PubSubConfig>() ?? new PubSubConfig();



// configuring swagger 
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "OPC UA Web API",
        Version = "v1"
    });
});

// allowing all domains
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
    );
});

// registeing the hierarchy so we can use this in polling and pubsub services
builder.Services.AddSingleton(hierarchy);
builder.Services.AddSingleton<IOpcClient, OpcClient>();
builder.Services.AddScoped<IOpcUaService, OpcUaService>();
builder.Services.AddSingleton<OpcSubscriptionBridge>();
builder.Services.AddSingleton<IPubSubService, PubSubService>();
builder.Services.AddHostedService<PollingService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();


using (var scope = app.Services.CreateScope())
{
    var opcUaService = scope.ServiceProvider.GetRequiredService<IOpcUaService>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    logger.LogInformation("🚀 Initializing OPC UA Service...");
    await opcUaService.InitializeAsync();
    logger.LogInformation("✓ OPC UA Service ready");
}




//run the app
Log.Information("🚀 Application started");
using (var scope = app.Services.CreateScope())
{
    var opcClient = scope.ServiceProvider.GetRequiredService<IOpcClient>();
    Console.WriteLine("Starting browse...");
    opcClient.BrowseAndPrint();
    
}
await app.RunAsync();



