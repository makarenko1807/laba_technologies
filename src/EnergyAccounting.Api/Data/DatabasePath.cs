
namespace EnergyAccounting.Api.Data;

public static class DatabasePath
{
    public static string GetDatabaseFilePath()
    {
        string localFolder = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localFolder))
        {
            localFolder = Environment.GetFolderPath(
                Environment.SpecialFolder.UserProfile);

            localFolder = Path.Combine(
                localFolder,
                ".local",
                "share");
        }

        string databaseFolder = Path.Combine(
            localFolder,
            "EnergyAccounting");

        Directory.CreateDirectory(databaseFolder);

        return Path.Combine(
            databaseFolder,
            "energyaccounting.db");
    }

    public static string GetConnectionString()
    {
        return $"Data Source={GetDatabaseFilePath()}";
    }
}
