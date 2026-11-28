using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

LoadDotEnv();
var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureAppConfiguration((context, configuration) =>
    {
        var built = configuration.Build();
        var vaultUri = built["Azure:KeyVault:VaultUri"];
        if (!string.IsNullOrWhiteSpace(vaultUri))
            configuration.AddAzureKeyVault(new Uri(vaultUri), new DefaultAzureCredential());
    })
    .ConfigureServices(services => services.AddHttpClient())
    .Build();

host.Run();

static void LoadDotEnv()
{
    var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (directory is not null)
    {
        var path = Path.Combine(directory.FullName, ".env");
        if (File.Exists(path))
        {
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#')) continue;
                var separator = line.IndexOf('=');
                if (separator <= 0) continue;
                var name = line[..separator].Trim();
                var value = line[(separator + 1)..].Trim().Trim('"').Trim('\'');
                if (!string.IsNullOrWhiteSpace(name) && Environment.GetEnvironmentVariable(name) is null)
                    Environment.SetEnvironmentVariable(name, value);
            }
            return;
        }
        directory = directory.Parent;
    }
}