using EchoSense.BlazorApp.Components;
using EchoSense.BlazorApp.Services;
using Blazored.LocalStorage;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Configure Blazor Circuit Options for better error handling
builder.Services.Configure<Microsoft.AspNetCore.Components.Server.CircuitOptions>(options =>
{
    if (builder.Environment.IsDevelopment())
    {
        options.DetailedErrors = true;
    }
});

// Add HTTP clients
builder.Services.AddHttpClient<IApiService, ApiService>();
builder.Services.AddHttpClient<IMLService, MLService>();

// Add default HttpClient with API base address (for pages that inject HttpClient directly)
builder.Services.AddHttpClient("", client =>
{
    client.BaseAddress = new Uri("http://localhost:5000");
});

// Add custom services
builder.Services.AddScoped<IApiService, ApiService>();
builder.Services.AddScoped<IMLService, MLService>();
builder.Services.AddScoped<IFileUploadService, FileUploadService>();
builder.Services.AddScoped<ILanguageService, LanguageService>();
builder.Services.AddScoped<IChatWidgetService, ChatWidgetService>();

// Add Blazored LocalStorage
builder.Services.AddBlazoredLocalStorage();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
