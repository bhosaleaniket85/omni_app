using Akka.Actor;
using Akka.DependencyInjection;
using Autofac.Extensions.DependencyInjection;
using Hangfire;
using Hangfire.MySql;
using JioCXRcs.CloudApi;
using JioJBMRcs.CloudApi;
using KarixMeta.CloudApi.Models;
using KarixMeta.CloudApi.Services;
using MailChimp.Net;
using MailChimp.Net.Interfaces;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using OmniApp.BackgroundServices.OutboundBGServices.ClickToCall.ApiCallingService;
using OmniApp.BackgroundServices.OutboundBGServices.ClickToCall.ApiCallingService.Core;
using OmniApp.BackgroundServices.OutboundBGServices.ClickToCall.SchedulerService;
using OmniApp.BackgroundServices.OutboundBGServices.ClickToCall.SchedulerService.Core;
using OmniApp.BackgroundServices.OutboundBGServices.TTS.ApiCallingService;
using OmniApp.BackgroundServices.OutboundBGServices.TTS.SchedulerService.Core;
using OmniApp.BackgroundServices.OutboundBGServices.TTS.TtsSchedulerService;
using OmniApp.BackgroundServices.OutboundBGServices.Voice.ApiCallingService;
using OmniApp.BackgroundServices.OutboundBGServices.Voice.OutboundSchedulerService;
using OmniApp.BackgroundServices.OutboundBGServices.Voice.SchedulerService.Core;
using OmniApp.BackgroundServices.RcsBGService.Core;
using OmniApp.Common;
using OmniApp.Common.Configuration;
using OmniApp.Common.Infrastructure;
using OmniApp.Common.Middleware;
using OmniApp.Core.Utilities;
using OmniApp.Data.RedisServices;
using OmniApp.Domain.Commons;
using OmniApp.Domain.Hubs;
using OmniApp.Domain.RCSModels.WebhookModels;
using OmniApp.Logging;
using OmniApp.Services.CronJobs.RCS;
using OmniApp.Services.EmailService;
using OmniApp.Services.ExportService;
using OmniApp.Services.FactoryServices.Outbound;
using OmniApp.Services.RCSServices;
using OmniApp.Services.RCSServices.Webhook;
using OmniApp.Services.RepoInterfaces;
using OmniApp.Services.RepoServices;
using OmniApp.Services.SaveMessage.RCS;
using OmniApp.Services.SMSServices.Webhook;
using OmniApp.Services.WhatsAppService.Configuration;
using OmniApp.UI.Areas.SMS.Components;
using OmniApp.UI.Areas.EMAIL.Components;
using OmniApp.UI.Areas.Voice.Models;
using OmniApp.UI.Components;
using OmniApp.UI.Models;
using SendGrid;
using Serilog;
using Serilog.Events;
using StackExchange.Redis;
using System.Net;
using System.Text;
using System.Text.Json;
using WhatsappBusiness.CloudApi;
var builder = WebApplication.CreateBuilder(args);


//builder.Services.AddSingleton<ILoggerFactoryService, LoggerFactoryService>();

//Log.Logger = new LoggerConfiguration()
//    .MinimumLevel.Information()
//    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning) // ASP.NET Core logs
//    .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
//    .MinimumLevel.Override("System.Net.Http", LogEventLevel.Warning)
//    .Enrich.FromLogContext()
//    .Enrich.WithThreadId()
//    .Enrich.WithProperty("App", "OmniApp")
//    .WriteTo.Async(a => a.File(
//        path: "Logs/WebAppLogs/WebApp-.log",
//        rollingInterval: RollingInterval.Day,
//        retainedFileCountLimit: 30,
//        fileSizeLimitBytes: 10L * 1024 * 1024 * 1024, // 10 GB max per file
//        buffered: false,
//        shared: false,
//        outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] ({UserName}/{ClientIP}/{Controller}/{Action}) [{Method} {Path}{Query}] TraceId={TraceId} UA={UserAgent} {Message:lj}{NewLine}{Exception}",
//        flushToDiskInterval: TimeSpan.FromSeconds(3)
//    ), bufferSize: 10000, blockWhenFull: false)
//    .CreateLogger();

Log.Logger = new LoggerConfiguration()
                        .MinimumLevel.Information()
                        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning) // ASP.NET Core logs
                        .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
                        .MinimumLevel.Override("System.Net.Http", LogEventLevel.Warning)
                        .Enrich.FromLogContext()
                        .Enrich.WithThreadId()
                        .Enrich.WithProperty("App", "OmniApp")
                        .WriteTo.Map(
                        le => le.Timestamp.Date,
                        (date, wt) => wt.Async(a => a.File(
                            path: AppContext.BaseDirectory + $"Logs/WebAppLogs/{date:dd-MM-yyyy}/Log_WebApp_.log",
                            rollingInterval: RollingInterval.Day,
                            retainedFileCountLimit: 30,
                            fileSizeLimitBytes: 12L * 1024 * 1024 * 1024,
                            shared: false,
                            buffered: true,
                            flushToDiskInterval: TimeSpan.FromSeconds(2),
                            encoding: Encoding.UTF8,
                          outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff} {Level:u3}] (User={UserName} IP={ClientIP} Ctrl={Controller} Act={Action}) [{Method} {Path}{Query}] UA={UserAgent} Trace={TraceId} Correlation={CorrelationId} {Message:lj}{NewLine}{Exception}"
                        ),
                        bufferSize: 10000,
                        blockWhenFull: false
                        ), sinkMapCountLimit: 10).CreateLogger();

builder.Host.UseSerilog(); // use DI-friendly logger

// 💡 Set ASP.NET ThreadPool early
ThreadPool.SetMinThreads(workerThreads: 512, completionPortThreads: 512);
ServicePointManager.DefaultConnectionLimit = 100_000;

//Environment.SetEnvironmentVariable("DOTNET_gcConcurrent", "1");
//Environment.SetEnvironmentVariable("DOTNET_gcServer", "1"); // Required for 64-core CPU

// ✅ Configure Kestrel for high payload & connection limits
builder.WebHost.ConfigureKestrel(options =>
{
    options.Configure(builder.Configuration.GetSection("Kestrel"));
    options.Limits.MaxRequestBodySize = null; // unlimited
    options.Limits.MaxConcurrentConnections = 100000;
    options.Limits.MaxConcurrentUpgradedConnections = 100000;
    options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(30);
    //options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
    options.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHangfire(config =>
{
    try
    {
        config.UseStorage(new MySqlStorage(
            builder.Configuration.GetConnectionString("HangfireConnectionString"),
            new MySqlStorageOptions
            {
                PrepareSchemaIfNecessary = true
            }));
    }
    catch (Exception ex)
    {
        Console.WriteLine("❌ Hangfire MySQL init failed: " + ex.ToString());
    }
});

builder.Services.AddHangfireServer();


// ✅ Form options (used for multipart/form-data and model binding limits)
builder.Services.Configure<FormOptions>(options =>
{
    options.ValueLengthLimit = int.MaxValue;
    options.MultipartBodyLengthLimit = long.MaxValue;
    options.MultipartHeadersLengthLimit = int.MaxValue;
});

// ✅ IIS hosting options (note: only used if you're using IIS)
builder.Services.Configure<IISServerOptions>(options =>
{
    options.MaxRequestBodySize = long.MaxValue;
    options.AllowSynchronousIO = false; // preferred
});


builder.Host.UseDefaultServiceProvider((_, options) =>
{
    options.ValidateScopes = false;
    options.ValidateOnBuild = false;
});

//builder.Services.Configure<SendGridOptions>(builder.Configuration.GetSection("SendGrid"));
//builder.Services.AddSingleton(new SendGridClient(builder.Configuration["SendGrid:ApiKey"]));
var sendGridApiKey = builder.Configuration["SendGrid:ApiKey"];
bool isUTCApp = false;

if (string.IsNullOrWhiteSpace(sendGridApiKey))
{
    // Logging (optional)
    Console.WriteLine("SendGrid API Key not found in configuration. Using fallback dummy key.");

    // Fallback dummy key (make sure it's invalid in production)
    sendGridApiKey = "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"; // Or throw error
}

builder.Services.AddSingleton(new SendGridClient(sendGridApiKey));
var apiKey = "2879a252dff1be01e81cb5d9b6159bf8-us22";
builder.Services.AddSingleton<IMailChimpManager>(new MailChimpManager(apiKey));
builder.Services.AddTransient<IMailchimpService, MailchimpService>();
builder.Services.AddSignalR();

builder.Services.AddSignalR()
    .AddHubOptions<RcsCampaignProgressHub>(options =>
    {
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
    });


//add configuration
builder.Host.ConfigureAppConfiguration((hostingContext, config) =>
{
    config.SetBasePath(hostingContext.HostingEnvironment.ContentRootPath);
    config.AddJsonFile("App_Data/appsettings.json", optional: false, reloadOnChange: true);
    config.AddEnvironmentVariables();
    if (args != null)
    {
        config.AddCommandLine(args);
        var settings = config.Build();
        var appsettings = settings["appsettings"];
        var param = settings["Directory"];
        if (!string.IsNullOrEmpty(appsettings) && !string.IsNullOrEmpty(param))
            config.AddJsonFile($"App_Data/{param}/appsettings.json", optional: false, reloadOnChange: true);
    }
});


try
{
    var sss = builder.Configuration["ISUTCApp"];
    isUTCApp = builder.Configuration["AppSettings:ISUTCApp"] == "1" ? true : false;
}
catch { }


//builder.Services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect("localhost:6379"));
var options = ConfigurationOptions.Parse("localhost:6379");
options.AbortOnConnectFail = false;
builder.Services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(options));
builder.Services.AddSingleton<IRedisCacheService, RedisCacheService>();


builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

//amey errorwise wise status info
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<ErrorWiseStatusViewComponent>();

//Priyanka ProductNotification wise status info
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<ProductNotificationViewComponent>();

// Add services to the container.

builder.Services.AddControllersWithViews();
builder.Configuration.AddEnvironmentVariables();

//load application settings
builder.Services.ConfigureServices(builder);

builder.Services.AddDataProtection(builder);
builder.Services.AddMvc(builder);
builder.Services.AddMiniProfiler();
builder.Services.AddHtmlMinification(builder);
builder.Services.AddWebEncoder();
builder.Services.AddDetectionDevice();
builder.Services.AddMvc().SetCompatibilityVersion(CompatibilityVersion.Version_2_2)
           .AddSessionStateTempDataProvider();
builder.Services.AddSession();

// swagger ui service 
builder.Services.AddControllers(options =>
{
    // Make sure all controllers are visible to API explorer
    options.Conventions.Add(new ApiExplorerIgnoreConvention());
})
.AddJsonOptions(options =>
{
    // Prevent potential infinite loops
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});

builder.Services.AddControllersWithViews(options =>
{
    // Mark non-API controllers to be ignored by ApiExplorer
    options.Conventions.Add(new ApiExplorerIgnoreConvention());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("Common", new OpenApiInfo { Title = "Omni APIs", Version = "v1" });
    c.SwaggerDoc("SMS", new OpenApiInfo { Title = "SMS API", Version = "v1" });
    c.SwaggerDoc("Voice", new OpenApiInfo { Title = "Voice API", Version = "v1" });
    c.SwaggerDoc("RCS", new OpenApiInfo { Title = "RCS API", Version = "v1" });
    c.SwaggerDoc("CTC", new OpenApiInfo { Title = "CTC API", Version = "v1" });

    c.DocInclusionPredicate((docName, apiDesc) =>
    {
        var groupName = apiDesc.GroupName?.ToLower() ?? string.Empty;

        return docName.ToLowerInvariant() switch
        {
            "sms" => groupName == "sms",
            "email" => groupName == "email",
            "voice" => groupName == "voice",
            "rcs" => groupName == "rcs",
            "ctc" => groupName == "ctc",
            "common" => groupName == "common",
            _ => false
        };
    });
});



var config = new AppConfig();
builder.Configuration.GetSection("Application").Bind(config);
//if (config.AllowNonAsciiCharInHeaders)
//{
//    builder.WebHost.ConfigureKestrel(options =>
//    {
//        options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(1);
//        options.Limits.MaxRequestBodySize = 6104857600;
//        options.ResponseHeaderEncodingSelector = _ => Encoding.UTF8;
//    });
//}


// Start Part for allowed background service only for production 
var env = builder.Environment;
bool isProductionApp = env.IsEnvironment("Development");

builder.Services.AddSingleton<IAuditService, AuditService>();


#region RCS Background Process


builder.Services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();


builder.Services.AddSingleton<ISmsWebhookQueueService, SmsWebhookQueueService>();
builder.Services.AddSingleton<IFileReaderService, FileReaderService>();
builder.Services.AddSingleton<IRcsCampaignDispatcher, RcsCampaignDispatcher>();
//builder.Services.AddSingleton<IRcsWebhookQueueService, RcsWebhookQueueService>();
builder.Services.AddSingleton<IRcsMessageUpdaterService, RcsMessageUpdaterService>();
builder.Services.AddSingleton<IRcsDBHelperService, RcsDBHelperService>();
builder.Services.AddSingleton<IJioCxRcsSenderClient, JioCxRcsSenderClient>();
builder.Services.AddSingleton<IJioJBMRcsSenderClient, JioJBMRcsSenderClient>();
builder.Services.AddSingleton<IRcsAgentCacheService, RcsAgentCacheService>();
builder.Services.AddSingleton<ISmsSenderService, SmsSenderService>();
builder.Services.AddSingleton<IRcsWebhookRouterService, RcsWebhookRouterService>();

builder.Services.AddSingleton<IRCSMessageStatusUpdateService, RCSMessageStatusUpdateService>();


builder.Services.AddHttpClient("OmniApp", client =>
{
    //client.BaseAddress = new Uri("https://rcsapi-uat.jiocx.com/api/v1/");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
});

//if (isUTCApp)
//{
//    // ===== Misc Services =====
//    builder.Services.AddHostedService<RcsQueueBackgroundService>();
//}
#endregion

#region Voice BackgroundServices

// ===== Factories =====
builder.Services.AddSingleton<ISaveRcsMessageFactory, SaveRcsMessageFactory>();
builder.Services.AddSingleton<ISaveVoiceCallFactory, SaveVoiceCallFactory>();
builder.Services.AddSingleton<ISaveClickToCallFactory, SaveClickToCallFactory>();
builder.Services.AddSingleton<ISaveTtsCallFactory, SaveTtsCallFactory>();

// ===== Processors =====
builder.Services.AddSingleton<IVoiceScheduleCallProcessor, VoiceScheduleCallProcessor>();
builder.Services.AddSingleton<ITtsScheduleCallProcessor, TtsScheduleCallProcessor>();
builder.Services.AddSingleton<ICtcScheduleCallProcessor, CtcScheduleCallProcessor>();
builder.Services.AddSingleton<IVoiceCallRoutingWorker, VoiceCallRoutingWorker>();
builder.Services.AddSingleton<IVoiceCdrUpdateWorker, VoiceCdrUpdateWorker>();
builder.Services.AddSingleton<ITtsCallRoutingWorker, TtsCallRoutingWorker>();
builder.Services.AddSingleton<ITtsCdrUpdateWorker, TtsCdrUpdateWorker>();
builder.Services.AddSingleton<ICtcCampaignDispatcher, CtcCampaignDispatcher>();

// ===== Workers (Hosted Services) =====
builder.Services.AddHostedService<VoiceScheduleCallWorker>();
builder.Services.AddHostedService<TtsScheduleCallWorker>();
builder.Services.AddHostedService<CtcScheduleCallWorker>();
builder.Services.AddHostedService<CtcCampaignManagerWorker>();
builder.Services.AddHostedService<VoiceCallRoutingWorker>();
builder.Services.AddHostedService<VoiceCdrUpdateWorker>();
builder.Services.AddHostedService<TtsCallDispatchWorker>();
builder.Services.AddHostedService<TtsCallRoutingWorker>();
builder.Services.AddHostedService<TtsCdrUpdateWorker>();
if (isUTCApp)
{
    // ===== Misc Services =====
    builder.Services.AddHostedService<VoiceCallDispatchWorker>();
    builder.Services.AddSingleton<CtcCampaignDispatcher>();
}
#endregion

#region Actor System

//builder.Services.AddSingleton<IHubContext<RcsCampaignProgressHub>, HubContext<RcsCampaignProgressHub>>();

// Configure Akka.NET with DI
builder.Services.AddSingleton(provider =>
{
    var config = Akka.Configuration.ConfigurationFactory.Load();
    var bootstrap = BootstrapSetup.Create().WithConfig(config);

    // Setup DI resolver
    var diSetup = DependencyResolverSetup.Create(provider);
    var actorSystemSetup = bootstrap.And(diSetup);

    // Create ActorSystem with DI
    var actorSystem = ActorSystem.Create("OmniAkaaActorSystem", actorSystemSetup);
    return actorSystem;
});


//// Build the DI container
//var serviceProvider = builder.Services.BuildServiceProvider();

//// Create Akka DI setup
//var bootstrap = BootstrapSetup.Create();
//var diSetup = DependencyResolverSetup.Create(serviceProvider);

//var actorSystemSetup = bootstrap.And(diSetup);
////use serilog
////builder.Host.UseSerilog();
//var actorSystem = ActorSystem.Create("OmniAkaaActorSystem");
//builder.Services.AddSingleton(provider => actorSystem);

#endregion

#region WhatsApp BackgroundServices
builder.Services.Configure<KarixMetaOnboardingSettings>(builder.Configuration.GetSection("KarixSettings"));
builder.Services.AddSingleton<IWhatsAppBusinessClient, WhatsAppBusinessClient>();
builder.Services.AddSingleton<IKarixTemplateService, KarixTemplateService>();
builder.Services.AddScoped<IWhatsAppConfigProvider, WhatsAppConfigProvider>();
builder.Services.AddScoped<IKarixMetaOnbordingManager, KarixMetaOnbordingManager>();

#endregion

builder.Services.AddSignalR();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<GlobalExceptionFilter>();
});

var app = builder.Build();



//var loggerFactoryService = app.Services.GetRequiredService<ILoggerFactoryService>();

app.MapHub<UploadProgressHub>("/uploadProgressHub");

// Configure Swagger EARLY in the pipeline

app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value?.ToLowerInvariant();

    if (path != null && path.StartsWith("/swagger/") && (path.EndsWith("/swagger.json") || path.EndsWith("/index.html") || path == "/swagger"))
    {
        var group = path.Split('/').ElementAtOrDefault(2); // e.g., 'sms', 'voice', 'rcs', 'common'

        if (!string.IsNullOrEmpty(group))
        {
            //  Allow common without checking Enum
            if (group == "common")
            {
                await next();
                return;
            }

            // Map swagger group to EnumProducts
            var swaggerToEnumMap = new Dictionary<string, EnumProducts>(StringComparer.OrdinalIgnoreCase)
            {
                { "email", EnumProducts.SMS },
                { "sms", EnumProducts.SMS },
                { "voice", EnumProducts.Voice },
                { "rcs", EnumProducts.RCSMessage },
                { "ctc", EnumProducts.ClickToCall }
            };

            if (!swaggerToEnumMap.TryGetValue(group, out var productEnum))
            {
                context.Response.Redirect("/denied");
                return;
            }

            var workContext = context.RequestServices.GetRequiredService<IWorkContext>();
            var allowedProductEnums = await workContext.GetAllowedProductIdsAsync();

            if (!allowedProductEnums.Contains((int)productEnum))
            {
                context.Response.Redirect("/denied");
                return;
            }
        }
    }

    await next();
});

app.UseSwagger();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseStatusCodePagesWithReExecute("/404.html");
    app.UseHsts();
}

//app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseMiddleware<WorkContextMiddleware>();

app.ConfigureAppServices();

//exception handling
app.UseWCExceptionHandler();

//handle 400 errors (bad request)
app.UseBadRequestResult();

//handle 404 errors
app.UsePageNotFound();

//add responsive middleware (for detection)
app.UseWCDetection();

app.UseWCProfiler();

app.UseWCForwardedHeaders();

//app.UseWCHealthChecks();
app.UseMiddleware<SerilogRequestEnricherMiddleware>();

app.UseRouting();



app.UseAuthentication();
app.UseAuthorization();


//using (var scope = app.Services.CreateScope())
//{
//    var jobService = scope.ServiceProvider.GetRequiredService<IHangfireJobService>();
//    jobService.CreateJob("TestProduct", () => Console.WriteLine("🔥 Immediate Job"));
//    jobService.ScheduleJob("TestProduct", () => Console.WriteLine("⏳ Scheduled Job"), DateTime.Now.AddMinutes(2));
//    //jobService.Recurring("TestProduct", "test-daily-job", () => Console.WriteLine("🔁 Recurring Job"), Cron.Daily);
//}



//app.UseMiddleware<ThemeMiddleware>();
app.UseCookiePolicy();

var _loggerWebhook = LoggerFactoryService.GetLogger("JioCXRcsWebhookController", "RcsWebhookController");

app.MapPost("/", async (HttpContext context, IRcsWebhookRouterService _rcsWebhookRouterService) =>
{
    long start = Environment.TickCount64;    
    var traceId = context.TraceIdentifier;
    string apiRequestUniqueId = UniqueIdProvider.NextUniqueId;
    try
    {
        using var reader = new StreamReader(context.Request.Body);
        var rawBody = await reader.ReadToEndAsync();
        //string json = rawBody.GetRawText();
        _loggerWebhook.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; RCSWebhook: {rawBody}");

        if (string.IsNullOrWhiteSpace(rawBody))
        {
            _loggerWebhook.Error($"UniqueId: {apiRequestUniqueId}-{traceId}; Message: Empty body");
            return Results.BadRequest("Empty body");
        }
        try
        {
            //var options = new JsonSerializerOptions
            //{
            //    PropertyNameCaseInsensitive = true
            //};
            RcsWebhookWrapperData webhookRequestData = new RcsWebhookWrapperData { DateTimeReceived = DateTime.Now, HexUniqueId = apiRequestUniqueId, RawBody = rawBody };
            try
            {
                webhookRequestData.RcsWebhookWrapper = JsonHelper.FromJson<RcsWebhookWrapper>(rawBody.ToString());
                TimeZoneInfo indiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
                // Handle SendTime
                if (webhookRequestData?.RcsWebhookWrapper?.Entity?.sendTime != null)
                {
                    if (webhookRequestData.RcsWebhookWrapper.Entity.sendTime.ToString().EndsWith("Z", StringComparison.OrdinalIgnoreCase))
                    {
                        // Parse as UTC
                        var parsedUtc = DateTimeOffset.Parse(webhookRequestData.RcsWebhookWrapper.Entity.sendTime.ToString(), null, System.Globalization.DateTimeStyles.RoundtripKind);
                        // Convert to IST
                        DateTime istSendTime = TimeZoneInfo.ConvertTimeFromUtc(parsedUtc.UtcDateTime, indiaTimeZone);
                        webhookRequestData.RcsWebhookWrapper.Entity.SendDateTime = istSendTime;
                    }


                    //var parsed = DateTimeOffset.Parse(webhookRequestData.RcsWebhookWrapper.Entity.SendTime.ToString());
                    //if (parsed.Offset == TimeSpan.Zero) // Means UTC (offset is 00:00)
                    //{
                    //    DateTime utcSendTime = parsed.UtcDateTime;
                    //    DateTime istSendTime = TimeZoneInfo.ConvertTimeFromUtc(utcSendTime, indiaTimeZone);
                    //    webhookRequestData.RcsWebhookWrapper.Entity.SendDateTime = istSendTime;
                    //}
                }

                // Handle OrgMsgSendTime
                if (webhookRequestData?.RcsWebhookWrapper?.MetaData?.orgMsgSendTime != null)
                {


                    if (webhookRequestData.RcsWebhookWrapper.MetaData.orgMsgSendTime.ToString().EndsWith("Z", StringComparison.OrdinalIgnoreCase))
                    {
                        // Parse as UTC
                        var parsedUtc = DateTimeOffset.Parse(webhookRequestData?.RcsWebhookWrapper?.MetaData?.orgMsgSendTime.ToString(), null, System.Globalization.DateTimeStyles.RoundtripKind);
                        // Convert to IST
                        DateTime istSendTime = TimeZoneInfo.ConvertTimeFromUtc(parsedUtc.UtcDateTime, indiaTimeZone);
                        webhookRequestData.RcsWebhookWrapper.MetaData.SendDateTime = istSendTime;
                    }



                    //var parsedOrg = DateTimeOffset.Parse(webhookRequestData.RcsWebhookWrapper.MetaData.orgMsgSendTime.ToString());
                    //if (parsedOrg.Offset == TimeSpan.Zero) // UTC
                    //{
                    //    DateTime utcOrgTime = parsedOrg.UtcDateTime;
                    //    DateTime istOrgTime = TimeZoneInfo.ConvertTimeFromUtc(utcOrgTime, indiaTimeZone);
                    //    webhookRequestData.RcsWebhookWrapper.MetaData.SendDateTime = istOrgTime;
                    //}
                }

                //TimeZoneInfo indiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
                //// Convert SendTime if present
                //if (webhookRequestData?.RcsWebhookWrapper?.Entity?.SendTime != null)
                //{
                //    DateTime utcSendTime = DateTime.SpecifyKind(
                //        Convert.ToDateTime(webhookRequestData.RcsWebhookWrapper.Entity.SendTime),
                //        DateTimeKind.Utc
                //    );
                //    DateTime istSendTime = TimeZoneInfo.ConvertTimeFromUtc(utcSendTime, indiaTimeZone);
                //    webhookRequestData.RcsWebhookWrapper.Entity.SendTime = istSendTime;
                //}
                //// Convert OrgMsgSendTime if present
                //if (webhookRequestData?.RcsWebhookWrapper?.MetaData?.OrgMsgSendTime != null)
                //{
                //    DateTime utcOrgTime = DateTime.SpecifyKind(
                //        Convert.ToDateTime(webhookRequestData.RcsWebhookWrapper.MetaData.OrgMsgSendTime),
                //        DateTimeKind.Utc
                //    );
                //    DateTime istOrgTime = TimeZoneInfo.ConvertTimeFromUtc(utcOrgTime, indiaTimeZone);
                //    webhookRequestData.RcsWebhookWrapper.MetaData.OrgMsgSendTime = istOrgTime;
                //}

                var agentId = "";
                if (!string.IsNullOrEmpty(webhookRequestData.RcsWebhookWrapper.BotId))
                {
                    agentId = webhookRequestData.RcsWebhookWrapper.BotId;
                }
                await _rcsWebhookRouterService.ProcessUserEvents(agentId, webhookRequestData);
                long elapsedMs = Environment.TickCount64 - start;
                //_rcsWebhookQueueService.AddToWebhookQueue(rawBody);
                _loggerWebhook.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; success. TimeTakne: {elapsedMs.ToString()} ");
                context.Response.Headers["X-Server-Process-Ms"] = elapsedMs.ToString();
                context.Response.Headers["Connection"] = "close";   // <— force close after 200
                return Results.Ok("sucess");
            }
            catch (Exception ex)
            {
                _loggerWebhook.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: 500; Message: {ex}");
                return Results.StatusCode(500);
            }
        }
        catch (JsonException ex)
        {
            _loggerWebhook.Information($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: BadRequest; Message: {ex.Message}");
            return Results.BadRequest(new { error = "Invalid Webhook.", details = ex.Message });
        }
    }
    catch (IOException ex) when (ex.InnerException is ConnectionResetException)
    {
        _loggerWebhook.Error($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: ConnectionResetException/IOException; Message: {ex.Message}");
        return Results.BadRequest("Client disconnected.");
    }
    catch (Exception ex)
    {
        _loggerWebhook.Error($"UniqueId: {apiRequestUniqueId}-{traceId}; StatusCode: BadRequest; Message: {ex.Message}");
        return Results.StatusCode(500);
    }
});

app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");
app.MapAreaControllerRoute(
 name: "Admin",
 areaName: "Admin",
   pattern: "{area:exists}/{controller=ClientLists}/{action=Index}/{id?}");

app.MapAreaControllerRoute(
 name: "Client",
 areaName: "Client",
   pattern: "{area:exists}/{controller=ManageSenderId}/{action=Index}/{id?}");

app.MapAreaControllerRoute(
    name: "SmppConfig",
    areaName: "SmppConfig",
    pattern: "{area:exists}/{controller=TrafficRouting}/{action=GatewayToRouteAsync}/{id?}");

app.MapAreaControllerRoute(
 name: "SMS",
 areaName: "SMS",
   pattern: "{area:exists}/{controller=ManageSenderId}/{action=Index}/{id?}");
app.MapAreaControllerRoute(
 name: "Email",
 areaName: "Email",
   pattern: "{area:exists}/{controller=ManageSenderId}/{action=Index}/{id?}");
app.MapAreaControllerRoute(
 name: "OutBound",
 areaName: "OutBound",
   pattern: "{area:exists}/{controller=SoundFileResourcesId}/{action=Index}/{id?}");

app.MapAreaControllerRoute(
 name: "RCSMessage",
 areaName: "RCSMessage",
   pattern: "{area:exists}/{controller=ManageRCSFlow}/{action=Index}/{id?}");

app.MapAreaControllerRoute(
 name: "Reports",
 areaName: "Reports",
   pattern: "{area:exists}/{controller=GatewayReporting}/{action=Index}/{id?}");
app.MapAreaControllerRoute(
 name: "Exchange",
 areaName: "Exchange",
   pattern: "{area:exists}/{controller=AsteriskServer}/{action=Index}/{id?}");


app.MapAreaControllerRoute(
 name: "IVR",
 areaName: "IVR",
   pattern: "{area:exists}/{controller=UserDataIntegration}/{action=Index}/{id?}");


app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=VoiceConfiguration}/{action=Index}/{id?}");


app.UseEndpoints(endpoints =>
{
    endpoints.MapHub<RcsCampaignProgressHub>("/rcsCampaignProgressHub");
});

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        context.Response.ContentType = "application/json";

        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        var exception = exceptionHandlerPathFeature?.Error;

        var path = exceptionHandlerPathFeature?.Path ?? "unknown";
        Log.Logger.Error(exception, "Unhandled exception on path: {Path}", path);

        var env = app.Environment;

        var response = new
        {
            StatusCode = context.Response.StatusCode,
            Message = env.IsDevelopment() ? exception?.Message : "An unexpected error occurred.",
            Path = path,
            Details = env.IsDevelopment() ? exception?.StackTrace : null
        };

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    });
});
//var _logger = LoggerFactoryService.GetLogger("OmniApp", "OmniApp");
//try
//{
//    RecurringJob.AddOrUpdate<IRCSMessageStatusUpdateService>(
//        recurringJobId: "process-delivery-reports",
//        methodCall: service => service.ExecuteProcessAutoSentToDeliveryJob(),
//        cronExpression: "0 */8 * * *"  // ✅ every 8 hours
//    );
//}
//catch (Exception ex) { Log.Logger.Error($"Error@Recuring RCSMessageStatusUpdateService: {ex}"); }

app.UseHangfireDashboard();

app.Use(async (context, next) =>
{
    try
    {
        await next.Invoke();
    }
    catch (ConnectionResetException ex)
    {
        Log.Logger.Error("Error@ConnectionResetException: Error: ", ex);

        // Log once only if needed
    }
});
//ApplicationStatics.RcsMTAPIHitLogs.Info("Rcs api logs....");

app.Run();


//var builder = WebApplication.CreateBuilder(args);

//// Add services to the container.
//builder.Services.AddControllersWithViews();

//var app = builder.Build();

//// Configure the HTTP request pipeline.
//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Home/Error");
//    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
//    app.UseHsts();
//}

//app.UseHttpsRedirection();
//app.UseStaticFiles();

//app.UseRouting();

//app.UseAuthorization();

//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Home}/{action=Index}/{id?}");

//app.Run();
// Custom convention class to ensure all controllers are visible to API explorer