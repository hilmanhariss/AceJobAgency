using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using WebApplication1.Model;
using WebApplication1.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddDbContext<AuthDbContext>();
builder.Services.AddIdentity<IdentityUser, IdentityRole>().AddEntityFrameworkStores<AuthDbContext>();

// Add session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(1);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// Register custom services
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddSingleton<EncryptionService>();
builder.Services.AddScoped<PasswordValidator>();

// Register EmailService
builder.Services.AddScoped<EmailService>();

// Add HttpContextAccessor for getting IP addresses
builder.Services.AddHttpContextAccessor();

// Register background service to unlock accounts
builder.Services.AddHostedService<WebApplication1.BackgroundServices.AccountUnlockService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseSession();
app.UseMiddleware<WebApplication1.BackgroundServices.PasswordExpiryMiddleware>();

app.UseAuthorization();

app.MapRazorPages();

app.Run();
