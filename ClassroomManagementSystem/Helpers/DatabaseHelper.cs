using System;
using MySql.Data.MySqlClient;

namespace ClassroomManagementSystem.Helpers
{
    public static class DatabaseHelper
    {
        private static readonly string connectionString =
            "Server=thomas.proxy.rlwy.net;" +
            "Port=56862;" +
            "Database=classroom_db;" +
            "Uid=root;" +
            "Pwd=DzHZhRlBxgfuOWdLbXXcyOMtzWzfHonL;" +
            "SslMode=Required;";

        public static MySqlConnection GetConnection()
        {
            return new MySqlConnection(connectionString);
        }
    }
}