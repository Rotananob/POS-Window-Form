using System.Data;
using System.Data.SqlClient;

namespace POS_New
{
    public partial class Form1 : Form
    {
        private DatabaseConnection _dbConnection;

        public Form1()
        {
            InitializeComponent();
            _dbConnection = new DatabaseConnection();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Form initialization
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            // Validate input
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both username and password.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Validate credentials using parameterized query
            if (ValidateUserCredentials(username, password))
            {
                MessageBox.Show("Login successful!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                // Open MainForm
                MainForm mainForm = new MainForm();
                mainForm.Show();

                // Hide the login form
                this.Hide();
            }
            else
            {
                MessageBox.Show("Invalid username or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPassword.Clear();
                txtUsername.Focus();
            }
        }

        /// <summary>
        /// Validates user credentials against the users table using parameterized query
        /// </summary>
        private bool ValidateUserCredentials(string username, string password)
        {
            try
            {
                // Use parameterized query to prevent SQL injection
                string query = "SELECT COUNT(*) FROM users WHERE username = @username AND password = @password";

                using (SqlConnection connection = new SqlConnection(_dbConnection.GetConnection()))
                {
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Add parameters to prevent SQL injection
                        command.Parameters.AddWithValue("@username", username);
                        command.Parameters.AddWithValue("@password", password);

                        connection.Open();
                        int count = (int)command.ExecuteScalar();

                        return count > 0;
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}
