
namespace EnergyAccounting.Api.Data;

public static class DatabasePath
{
    public static string GetDatabaseFilePath()
    {
        string? testMode = Environment.GetEnvironmentVariable(
            "ENERGYACCOUNTING_TEST_DB");

        string localFolder = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localFolder))
        {
            localFolder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.UserProfile),
                ".local",
                "share");
        }

        string databaseFolder = Path.Combine(
            localFolder,
            "EnergyAccounting");

        Directory.CreateDirectory(databaseFolder);

        string fileName = string.Equals(
            testMode, "true", StringComparison.OrdinalIgnoreCase)
            ? "energyaccounting-test.db"
            : "energyaccounting.db";

        return Path.Combine(databaseFolder, fileName);
    }

    public static string GetConnectionString()
    {
        return $"Data Source={GetDatabaseFilePath()}";
    }
}
