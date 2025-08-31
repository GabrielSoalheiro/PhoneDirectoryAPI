using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using PhoneDirectoryAPI.Configuration;
using PhoneDirectoryAPI.Mappings;
using PhoneDirectoryAPI.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configuração do Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/phonedirectory-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// Configuração do MongoDB (APENAS ESSA LINHA NO INÍCIO)
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDbSettings"));

// Registra IMongoClient usando IOptions para garantir carregamento correto dos settings
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var config = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    return new MongoClient(config.ConnectionString);
});

// Registra IMongoDatabase usando IOptions também
builder.Services.AddScoped<IMongoDatabase>(sp =>
{
    var config = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    var client = sp.GetRequiredService<IMongoClient>();
    return client.GetDatabase(config.DatabaseName);
});

// Serviços
builder.Services.AddScoped<IContactService, ContactService>();

builder.Services.AddAutoMapper(new[] { typeof(ContactMappingProfile).Assembly });

// Controllers com validação de modelo
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .Select(e => new {
                    field = e.Key,
                    messages = e.Value?.Errors.Select(x => x.ErrorMessage)
                });

            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
            {
                message = "Dados inválidos",
                errors = errors
            });
        };
    });

// Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Phone Directory API",
        Version = "v1",
        Description = "API REST para gerenciamento de lista telefônica com MongoDB",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Gabriel Soalheiro",
            Email = "gabrielsoalheiro2016@gmail.com"
        }
    });

    // Incluir comentários XML
    var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Health Checks
builder.Services.AddHealthChecks()
    .AddMongoDb(
        clientFactory: sp => sp.GetRequiredService<IMongoClient>(),
        databaseNameFactory: sp => sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.DatabaseName
    );


var app = builder.Build();

// Configurar pipeline HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Phone Directory API v1");
        c.RoutePrefix = string.Empty; // Swagger na raiz
        c.DisplayRequestDuration();
    });
}

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

// Endpoint raiz com informações da API
app.MapGet("/", () => new
{
    name = "Phone Directory API",
    version = "1.0.0",
    description = "API REST para gerenciamento de lista telefônica",
    endpoints = new
    {
        documentation = "/swagger",
        health = "/health",
        contacts = "/api/contacts"
    }
});

// Criar índices do MongoDB na inicialização
await CreateMongoIndexes(app.Services);

try
{
    Log.Information("🚀 Iniciando Phone Directory API");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "❌ Aplicação falhou ao iniciar");
}
finally
{
    Log.CloseAndFlush();
}

// Método para criar índices do MongoDB
async Task CreateMongoIndexes(IServiceProvider serviceProvider)
{
    try
    {
        using var scope = serviceProvider.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        var collection = database.GetCollection<PhoneDirectoryAPI.Models.Contact>("contatos");

        // Índice de texto para busca
        var textIndex = Builders<PhoneDirectoryAPI.Models.Contact>.IndexKeys
            .Text(x => x.Nome)
            .Text(x => x.Email)
            .Text(x => x.Telefone);

        // Índice único para email
        var emailIndex = Builders<PhoneDirectoryAPI.Models.Contact>.IndexKeys
            .Ascending(x => x.Email);

        // Índice único para telefone
        var telefoneIndex = Builders<PhoneDirectoryAPI.Models.Contact>.IndexKeys
            .Ascending(x => x.Telefone);

        // Índice para data de criação
        var dateIndex = Builders<PhoneDirectoryAPI.Models.Contact>.IndexKeys
            .Descending(x => x.CriadoEm);

        var indexes = new[]
        {
            new CreateIndexModel<PhoneDirectoryAPI.Models.Contact>(textIndex),
            new CreateIndexModel<PhoneDirectoryAPI.Models.Contact>(emailIndex,
                new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<PhoneDirectoryAPI.Models.Contact>(telefoneIndex,
                new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<PhoneDirectoryAPI.Models.Contact>(dateIndex)
        };

        await collection.Indexes.CreateManyAsync(indexes);
        Log.Information("✅ Índices MongoDB criados com sucesso");
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "⚠️ Erro ao criar índices MongoDB (pode ser que já existam)");
    }
}