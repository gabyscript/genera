using Microsoft.Extensions.Configuration;

// appsettings.json primero; las variables de entorno lo sobrescriben
// (ej.: ConnectionStrings__PruebaGenera).
IConfigurationRoot configuracion = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

string? rutaArchivo = args.Length > 0 ? args[0] : configuracion["Importacion:RutaArchivo"];

Console.WriteLine($"Archivo a importar: {rutaArchivo}");
