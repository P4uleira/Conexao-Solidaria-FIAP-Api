using System.Text;
using System.Text.Json.Serialization;
using ConexaoSolidaria.Api.Dados;
using ConexaoSolidaria.Api.Infra;
using ConexaoSolidaria.Api.Mensageria;
using ConexaoSolidaria.Api.Seguranca;
using ConexaoSolidaria.Contracts;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

string ObterConexao(string nome) => config.GetConnectionString(nome) is { Length: > 0 } valor
    ? valor
    : throw new InvalidOperationException($"Configure ConnectionStrings__{nome}.");

// Dados
var conexaoDoacoes = ObterConexao("Doacoes");
builder.Services.AddDbContext<CampanhasDbContext>(o => o.UseNpgsql(ObterConexao("Campanhas")));
builder.Services.AddSingleton(_ => new TotaisArrecadados(conexaoDoacoes));
builder.Services.Configure<GestorInicialOptions>(config.GetSection(GestorInicialOptions.Secao));
builder.Services.AddSingleton<InicializadorDoBanco>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<InicializadorDoBanco>());
builder.Services.AddSingleton(TimeProvider.System);

// Mensageria
builder.Services.Configure<RabbitMqOptions>(config.GetSection(RabbitMqOptions.Secao));
builder.Services.AddSingleton<PublicadorDeDoacoes>();
builder.Services.AddSingleton<IPublicadorDeDoacoes>(sp => sp.GetRequiredService<PublicadorDeDoacoes>());

// Autenticação e perfis
builder.Services.AddOptions<JwtOptions>()
    .Bind(config.GetSection(JwtOptions.Secao))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<GeradorDeToken>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
    {
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Value.Issuer,
            ValidAudience = jwt.Value.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Value.Key)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = GeradorDeToken.ClaimPerfil,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorization();

// HTTP
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorDeExcecoes>();
builder.Services.AddHealthChecks()
    .AddCheck<BancoHealthCheck>("campanhas_db", timeout: TimeSpan.FromSeconds(5))
    .AddCheck<TotaisHealthCheck>("doacoes_db", timeout: TimeSpan.FromSeconds(5))
    .AddCheck<BrokerHealthCheck>("rabbitmq", timeout: TimeSpan.FromSeconds(5));
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Conexão Solidária", Version = "v1" });
    o.IncludeXmlComments(typeof(Program).Assembly);
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Cole aqui o token devolvido por POST /api/auth/login.",
    });
    o.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc)] = [],
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI();
app.UseRouting();
app.UseHttpMetrics();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health");
app.MapMetrics();

app.Run();
