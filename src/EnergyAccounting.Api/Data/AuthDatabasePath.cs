namespace EnergyAccounting.Api.Data;

public static class AuthDatabasePath
{
    public static string GetConnectionString()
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

        string databasePath = Path.Combine(
            databaseFolder,
            "users.db");

        return $"Data Source={databasePath}";
    }
}