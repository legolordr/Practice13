using Arch.WebApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Arch.WebApi.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private string TestDb = "test.db";
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(config =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:SQLite"] = $"Data Source={TestDb}"
            });
        });
        base.ConfigureWebHost(builder);
    }
    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        File.Delete(TestDb);
    }
}