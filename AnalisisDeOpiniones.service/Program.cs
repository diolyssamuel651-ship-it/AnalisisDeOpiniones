using AnalisisDeOpiniones.Data.Configuracion;
using AnalisisDeOpiniones.Data.Interfaces;
using AnalisisDeOpiniones.Data.Persistence.Repositories.Api;
using AnalisisDeOpiniones.Data.Persistence.Repositories.Csv;
using AnalisisDeOpiniones.Data.Persistence.Repositories.Db;
using AnalisisDeOpiniones.Data.Persistence.Repositories.Dw;
using AnalisisDeOpiniones.service;
using AnalisisDeOpiniones.service.Cargadores;
using AnalisisDeOpiniones.service.Extractores;
using AnalisisDeOpiniones.service.Interfaces;
using AnalisisDeOpiniones.service.Services;
using AnalisisDeOpiniones.service.Transformadores;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<EtlOptions>(builder.Configuration.GetSection("Etl"));

// Capa Data
builder.Services.AddScoped(typeof(IFileReaderRepository<>), typeof(CsvFileReaderRepository<>));
builder.Services.AddScoped<IOpinionesDbRepository, OpinionesDbRepository>();
builder.Services.AddHttpClient<IComentariosApiClient, ComentariosApiClient>((sp, client) =>
{
    var api = sp.GetRequiredService<IOptions<EtlOptions>>().Value.Api;
    client.BaseAddress = new Uri(api.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(api.TimeoutSegundos);
});
builder.Services.AddScoped<IDimensionesRepository, DimensionesRepository>();
builder.Services.AddScoped<IHechosRepository, HechosRepository>();

// Capa Process: extracción
builder.Services.AddSingleton<IStagingWriter, StagingWriter>();
builder.Services.AddScoped<IExtractor, CsvExtractor>();
builder.Services.AddScoped<IExtractor, DatabaseExtractor>();
builder.Services.AddScoped<IExtractor, ApiExtractor>();

// Capa Process: carga de dimensiones (en este orden)
builder.Services.AddSingleton<IStagingReader, StagingReader>();
builder.Services.AddScoped<ICargadorDimension, CargadorDimTiempo>();
builder.Services.AddScoped<ICargadorDimension, CargadorDimFuente>();
builder.Services.AddScoped<ICargadorDimension, CargadorDimProducto>();
builder.Services.AddScoped<ICargadorDimension, CargadorDimCliente>();

// Capa Process: carga de hechos
builder.Services.AddScoped<IConstructorOpiniones, ConstructorOpiniones>();
builder.Services.AddScoped<ICargadorHechos, CargadorFactOpinion>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();