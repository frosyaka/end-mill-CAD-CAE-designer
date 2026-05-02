using System;
using System.Collections.Generic;
using System.Data.OleDb;
using WindowsFormsApp1.Domain;

namespace WindowsFormsApp1.Infrastructure
{
    internal sealed class GostDatabaseReader
    {
        private const string ProviderName = "Microsoft.ACE.OLEDB.12.0";
        private const string CutterTableName = "Таблица1";
        private readonly string connectionString;

        public GostDatabaseReader(AppSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            connectionString = $"Provider={ProviderName};Data Source={settings.GetDatabasePath()};";
        }

        public GostCutterData ReadById(int rowNumber)
        {
            const string query = "SELECT d, l, L1, f1, h, r, f2, l2 FROM " + CutterTableName + " WHERE Код = ?";

            using (OleDbConnection connection = new OleDbConnection(connectionString))
            using (OleDbCommand command = new OleDbCommand(query, connection))
            {
                command.Parameters.AddWithValue("@Код", rowNumber);
                connection.Open();

                using (OleDbDataReader reader = command.ExecuteReader())
                {
                    if (reader == null || !reader.Read())
                    {
                        return null;
                    }

                    return new GostCutterData
                    {
                        D = ReadDouble(reader, 0),
                        L = ReadDouble(reader, 1),
                        L1 = ReadDouble(reader, 2),
                        F1 = ReadDouble(reader, 3),
                        H = ReadDouble(reader, 4),
                        R = ReadDouble(reader, 5),
                        F2 = ReadDouble(reader, 6),
                        L2 = ReadDouble(reader, 7)
                    };
                }
            }
        }

        public string[] GetDiameters()
        {
            const string query = "SELECT d FROM " + CutterTableName;
            List<string> diameters = new List<string>();

            using (OleDbConnection connection = new OleDbConnection(connectionString))
            using (OleDbCommand command = new OleDbCommand(query, connection))
            {
                connection.Open();

                using (OleDbDataReader reader = command.ExecuteReader())
                {
                    while (reader != null && reader.Read())
                    {
                        diameters.Add(ReadDouble(reader, 0).ToString());
                    }
                }
            }

            return diameters.ToArray();
        }

        private static double ReadDouble(OleDbDataReader reader, int index)
        {
            if (reader.IsDBNull(index))
            {
                return 0d;
            }

            return Convert.ToDouble(reader[index]);
        }
    }
}
