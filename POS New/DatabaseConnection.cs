using System.Data;
using System.Data.SqlClient;

namespace POS_New
{
    public class DatabaseConnection
    {
        private readonly string _connectionString;

        public DatabaseConnection()
        {
            _connectionString = GetConnection();
        }

        /// <summary>
        /// Returns a generic SQL connection string for a local database named 'dbpos'
        /// </summary>
        public string GetConnection()
        {
            return "Server=localhost;Database=dbpos;Integrated Security=true;";
        }

        /// <summary>
        /// Executes a SQL query and returns the result as a DataTable
        /// </summary>
        /// <param name="query">The SQL query to execute</param>
        /// <returns>A DataTable containing the query results</returns>
        public DataTable ExecuteQuery(string query)
        {
            DataTable dataTable = new DataTable();

            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        adapter.Fill(dataTable);
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Database error: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new Exception($"An error occurred while executing the query: {ex.Message}", ex);
            }

            return dataTable;
        }

        /// <summary>
        /// Executes a non-query command (INSERT, UPDATE, DELETE)
        /// </summary>
        /// <param name="query">The SQL command to execute</param>
        /// <returns>The number of rows affected</returns>
        public int ExecuteNonQuery(string query)
        {
            int rowsAffected = 0;

            try
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        rowsAffected = command.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Database error: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new Exception($"An error occurred while executing the command: {ex.Message}", ex);
            }

            return rowsAffected;
        }
    }
}
