using RopeParison.Api;
using RopeParison.Protocol.Persistence;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using RopeParison.Logic;
using RopeParison.Logic.Services;
using RopeParison.Data;
using RopeParison.Data.Services;
using Syncfusion.Blazor;
using Serilog;
using RopeParison.Security;
using RopeParison.Security.Services;
using RopeParison.GraphHelpers;

var builder = WebApplication.CreateBuilder(args);

var dataConnectionString = builder.Configuration.GetConnectionString("dataConnection") ?? throw new NullReferenceException("No dataConnection string in config");
var securityConnectionString = builder.Configuration.GetConnectionString("securityConnection") ?? throw new NullReferenceException("No securityConnection string in config");

//--------------------------------------------------------------------
// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddSyncfusionBlazor();
var syncfusionLicense = builder.Configuration["Syncfusion:LicenseKey"];
if (!string.IsNullOrWhiteSpace(syncfusionLicense))
{
    Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(syncfusionLicense);
}


builder.Services.AddTransient<IRopeDataService, RopeDataService>();
builder.Services.AddTransient<IRopeEditSuggestionDataService, RopeEditSuggestionDataService>();
builder.Services.AddTransient<IBrandDataService, BrandDataService>();

builder.Services.AddTransient<IRopeService, RopeService>();
builder.Services.AddTransient<IBrandService, BrandService>();
builder.Services.AddTransient<ICategoryService, CategoryService>();

builder.Services.AddTransient<IPasswordSecurityService, PasswordSecurityServiceSettingsBased>();
builder.Services.AddTransient<IPasswordService, PasswordService>();

builder.Services.AddTransient<IGraphService, GraphService>();

builder.Services.AddDbContextFactory<DataContext>((DbContextOptionsBuilder options) => options.UseSqlServer(dataConnectionString));
builder.Services.AddDbContextFactory<SecurityContext>((DbContextOptionsBuilder options) => options.UseSqlServer(securityConnectionString));
//--------------------------------------------------------------------

//-------------------
//Log
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();
builder.Host.UseSerilog();
Log.Information("Application starting.");
//-------------------

builder.Services.AddV1RateLimiting(builder.Configuration);
builder.Services.AddMobileUi();

var app = builder.Build();

app.UseAppServiceClientAddress(app.Configuration);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

app.UseMobileUiFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();

app.MapV1Api();
app.MapMobileUi();
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
