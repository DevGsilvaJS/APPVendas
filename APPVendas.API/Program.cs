using APPVendas.Infrastructure.Persistence;
using APPVendas.Application.Abstractions.Repositories;
using APPVendas.Application.Abstractions.Services;
using APPVendas.Application.Services;
using APPVendas.Domain.Entities;
using APPVendas.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Render injeta PORT. Em Docker sem PORT, Production escuta 8080. Development usa launchSettings.
var portEnv = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(portEnv))
    builder.WebHost.UseUrls($"http://0.0.0.0:{portEnv}");
else if (builder.Environment.IsProduction())
    builder.WebHost.UseUrls("http://0.0.0.0:8080");

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppVendasDbContext>(options =>
{
    var cs = PostgresConnectionStringResolver.Resolve(builder.Configuration);
    if (builder.Environment.IsProduction() && string.IsNullOrWhiteSpace(cs))
    {
        throw new InvalidOperationException(
            "Connection string ausente. No Render: vincule o PostgreSQL ao serviço (DATABASE_URL) ou defina ConnectionStrings__Default.");
    }

    options.UseNpgsql(cs!);
});

// Clean Architecture (DI)
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IClienteReadRepository, ClienteReadRepository>();
builder.Services.AddScoped<IPagamentoReadRepository, PagamentoReadRepository>();
builder.Services.AddScoped<IVendaEntregaRepository, VendaEntregaRepository>();
builder.Services.AddScoped<IVendaAtualizacaoRepository, VendaAtualizacaoRepository>();
builder.Services.AddScoped<IVendaReadRepository, VendaReadRepository>();
builder.Services.AddScoped<IVendaPagamentoReadRepository, VendaPagamentoReadRepository>();
builder.Services.AddScoped<IVendaDetalheReadRepository, VendaDetalheReadRepository>();
builder.Services.AddScoped<ILojaReadRepository, LojaReadRepository>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IVendaService, VendaService>();
builder.Services.AddScoped<IFormaPagamentoService, FormaPagamentoService>();
builder.Services.AddScoped<ILojaService, LojaService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("cors", p =>
        p
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .SetIsOriginAllowed(_ => true));
});

var app = builder.Build();

if (app.Configuration.GetValue("Database:ApplyMigrations", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppVendasDbContext>();
    await db.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Em Development o front consome via http://localhost:5009.
// O redirecionamento HTTPS gera 307 no preflight (OPTIONS), e o browser bloqueia redirect em preflight.
// Com PORT (Docker/Render), o TLS termina no proxy; não forçar redirect no Kestrel.
var useHttpsRedirect = !app.Environment.IsDevelopment() && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PORT"));
if (useHttpsRedirect)
{
    app.UseHttpsRedirection();
}

app.UseCors("cors");

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

await SeedMeiosPagamentoAsync(app.Services);

app.Run();

static async Task SeedMeiosPagamentoAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppVendasDbContext>();

    if (await db.MeiosPagamento.AnyAsync() || await db.FormasPagamento.AnyAsync())
        return;

    var dinheiro = new MeioPagamento { MpgDescricao = "DINHEIRO", MpgStatus = 1 };
    var pix = new MeioPagamento { MpgDescricao = "PIX", MpgStatus = 1 };
    var cartaoCredito = new MeioPagamento { MpgDescricao = "CARTÃO DE CRÉDITO", MpgStatus = 1 };

    db.MeiosPagamento.AddRange(dinheiro, pix, cartaoCredito);
    await db.SaveChangesAsync();

    db.FormasPagamento.Add(new FormaPagamento
    {
        MpgId = dinheiro.MpgId,
        FpgDescricao = "DINHEIRO",
        FpgNumeroParcela = 1,
        FpgStatus = 1,
    });

    db.FormasPagamento.Add(new FormaPagamento
    {
        MpgId = pix.MpgId,
        FpgDescricao = "PIX",
        FpgNumeroParcela = 1,
        FpgStatus = 1,
    });

    for (var p = 1; p <= 12; p++)
    {
        db.FormasPagamento.Add(new FormaPagamento
        {
            MpgId = cartaoCredito.MpgId,
            FpgDescricao = "CARTÃO DE CRÉDITO",
            FpgNumeroParcela = p,
            FpgStatus = 1,
        });
    }

    await db.SaveChangesAsync();
}
