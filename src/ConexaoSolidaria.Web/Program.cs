using ConexaoSolidaria.Web.Components;
using ConexaoSolidaria.Web.Servicos;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// As páginas são renderizadas no servidor. O navegador nunca recebe o token da API:
// ele fica dentro do cookie de sessão, cifrado e inacessível a JavaScript.
builder.Services.AddRazorComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "conexao-solidaria";
    o.LoginPath = "/entrar";
    o.AccessDeniedPath = "/sem-acesso";
    o.ReturnUrlParameter = "voltar";
    o.SlidingExpiration = false;
});
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();

var apiUrl = builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Configure Api__BaseUrl com o endereço da API.");
builder.Services.AddHttpClient<ApiClient>(c =>
{
    c.BaseAddress = new Uri(apiUrl);
    c.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/erro", createScopeForErrors: true);
app.UseStatusCodePagesWithReExecute("/nao-encontrada", createScopeForStatusCodePages: true);

// Token recusado pela API: encerra a sessão e pede um novo login.
app.Use(async (http, next) =>
{
    try
    {
        await next();
    }
    catch (SessaoExpiradaException) when (!http.Response.HasStarted)
    {
        await http.SignOutAsync();
        http.Response.Redirect("/entrar?expirada=true");
    }
});

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");
app.MapPost("/sair", async (HttpContext http, IAntiforgery antiforgery) =>
{
    if (!await antiforgery.IsRequestValidAsync(http))
        return Results.BadRequest();
    await http.SignOutAsync();
    return Results.LocalRedirect("/");
});
app.MapRazorComponents<App>();

app.Run();
