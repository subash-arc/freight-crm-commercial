using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Scalar.AspNetCore;
using Trident.Crm.Api.Auth;
using Trident.Crm.Api.Background;
using Trident.Crm.Api.Infrastructure;
using Trident.Crm.Business;
using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Data access (DAL) and business layer
builder.Services.AddCrmDataAccess(o => builder.Configuration.GetSection("Oracle").Bind(o));
builder.Services.AddCrmBusiness();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();

// API
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CrmExceptionHandler>();
builder.Services.AddOpenApi();

// Authentication: JWT bearer from your identity provider (Entra ID, ADFS, Keycloak...).
// In Development an "X-Dev-User: <login>" header is also accepted so the UI works before SSO is set up.
var auth = builder.Services.AddAuthentication(o =>
{
    o.DefaultScheme = builder.Environment.IsDevelopment() ? "Smart" : JwtBearerDefaults.AuthenticationScheme;
});
auth.AddJwtBearer(o =>
{
    o.Authority = builder.Configuration["Auth:Authority"];
    o.Audience = builder.Configuration["Auth:Audience"];
    o.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
});
if (builder.Environment.IsDevelopment())
{
    auth.AddScheme<AuthenticationSchemeOptions, DevHeaderAuthHandler>(DevHeaderAuthHandler.SchemeName, null);
    auth.AddPolicyScheme("Smart", "JWT or dev header", o => o.ForwardDefaultSelector = ctx =>
        ctx.Request.Headers.ContainsKey(DevHeaderAuthHandler.Header) ? DevHeaderAuthHandler.SchemeName : JwtBearerDefaults.AuthenticationScheme);
}
builder.Services.AddAuthorization();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
    .AllowAnyHeader().AllowAnyMethod()));

// Background work: webhook delivery and the nightly expiry job
if (builder.Configuration.GetValue("BackgroundJobs:Enabled", true))
{
    builder.Services.AddHostedService<WebhookDispatcherJob>();
    builder.Services.AddHostedService<NightlyJob>();
}

var app = builder.Build();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // interactive API docs at /scalar
}
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();

public partial class Program;
