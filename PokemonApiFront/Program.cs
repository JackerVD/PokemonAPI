using PokemonApiFront.Components;
using PokemonApiFront.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var apiBaseUrl = builder.Configuration["PokemonApi:BaseUrl"]
    ?? throw new InvalidOperationException(
        "No se ha configurado PokemonApi:BaseUrl.");

builder.Services.AddHttpClient("PokemonApi", client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

builder.Services.AddScoped<PokemonsApiService>();
builder.Services.AddScoped<MovimientosApiService>();
builder.Services.AddScoped<MisPokemonsApiService>();
builder.Services.AddScoped<CombatesApiService>();
builder.Services.AddScoped<ToastService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();