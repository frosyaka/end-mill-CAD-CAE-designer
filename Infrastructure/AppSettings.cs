using System;
using System.Configuration;
using System.IO;

namespace WindowsFormsApp1.Infrastructure
{
    public sealed class AppSettings
    {
        private const string DatabasePathKey = "DatabasePath";
        private const string SaveDirectoryKey = "SaveDirectory";
        private const string DefaultDatabasePath = "Database2.accdb";

        public string GetDatabasePath()
        {
            return ResolvePath(ConfigurationManager.AppSettings[DatabasePathKey], DefaultDatabasePath);
        }

        public string GetSaveDirectory()
        {
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            return ResolvePath(ConfigurationManager.AppSettings[SaveDirectoryKey], desktopPath);
        }

        private static string ResolvePath(string configuredPath, string fallbackPath)
        {
            string path = string.IsNullOrWhiteSpace(configuredPath) ? fallbackPath : configuredPath;
            path = Environment.ExpandEnvironmentVariables(path);

            if (Path.IsPathRooted(path))
            {
                return path;
            }

            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path));
        }
    }
}
