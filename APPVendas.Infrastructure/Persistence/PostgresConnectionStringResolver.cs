using Microsoft.Extensions.Configuration;
using Npgsql;

namespace APPVendas.Infrastructure.Persistence;

/// <summary>
/// Resolve a connection string do PostgreSQL: primeiro ConnectionStrings:Default,
/// depois DATABASE_URL (comum em Render, Heroku, Railway).
/// </summary>
public static class PostgresConnectionStringResolver
{
    public static string? Resolve(IConfiguration configuration)
    {
        var cs = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(cs))
            return cs;

        var url = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (string.IsNullOrWhiteSpace(url))
            return null;

        return FromDatabaseUrl(url);
    }

    public static string FromDatabaseUrl(string databaseUrl)
    {
        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";

        var database = uri.AbsolutePath.TrimStart('/').Split('?')[0];
        if (string.IsNullOrEmpty(database))
            database = "postgres";

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port == -1 ? 5432 : uri.Port,
            Username = username,
            Password = password,
            Database = database,
            SslMode = SslMode.Require,
        };

        return builder.ConnectionString;
    }
}
