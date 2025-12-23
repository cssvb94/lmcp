using LMCP.Server.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var services = new ServiceCollection();

// Test configuration loading
var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

services.Configure<StorageSettings>(configuration.GetSection("Memory:Storage"));
services.Configure<OllamaSettings>(configuration.GetSection("Memory:Ollama"));
services.Configure<SearchSettings>(configuration.GetSection("Memory:Search"));
services.Configure<OptimizationSettings>(configuration.GetSection("Memory:Optimization"));

var serviceProvider = services.BuildServiceProvider();

try
{
    var storageSettings = serviceProvider.GetRequiredService<StorageSettings>();
    Console.WriteLine("StorageSettings resolved successfully");
    Console.WriteLine($"MemosDirectory: {storageSettings.MemosDirectory}");
    Console.WriteLine($"IndexFile: {storageSettings.IndexFile}");
}
catch (Exception ex)
{
    Console.WriteLine($"Error resolving StorageSettings: {ex.Message}");
}