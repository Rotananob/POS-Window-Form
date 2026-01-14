using System.Data;
using System.Data.SqlClient;

namespace POS_New
{
    public partial class MainForm : Form
    {
        private DatabaseConnection _dbConnection;
        private Label lblBarcodeSearch;
        private TextBox txtBarcodeSearch;
        private Button btnSearch;
        private DataGridView dgvCart;
        private Label lblTotalAmount;
        private Button btnPay;

        public MainForm()
        {
            InitializeComponent();
            _dbConnection = new DatabaseConnection();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            // Initialize DataGridView columns
            SetupDataGridViewColumns();
        }

        /// <summary>
        /// Sets up the DataGridView columns for the cart
        /// </summary>
        private void SetupDataGridViewColumns()
        {
            dgvCart.Columns.Clear();
            dgvCart.Columns.Add("ProductId", "Product ID");
            dgvCart.Columns.Add("ProductName", "Product Name");
            dgvCart.Columns.Add("UnitPrice", "Unit Price");
            dgvCart.Columns.Add("Quantity", "Quantity");
            dgvCart.Columns.Add("Total", "Total");

            // Set column widths
            dgvCart.Columns["ProductId"].Width = 80;
            dgvCart.Columns["ProductName"].Width = 200;
            dgvCart.Columns["UnitPrice"].Width = 100;
            dgvCart.Columns["Quantity"].Width = 80;
            dgvCart.Columns["Total"].Width = 100;

            // Set column properties
            dgvCart.Columns["UnitPrice"].DefaultCellStyle.Format = "C2";
            dgvCart.Columns["Total"].DefaultCellStyle.Format = "C2";
        }

        /// <summary>
        /// Searches for a product by Barcode or ProductId from tbl_products table
        /// </summary>
        /// <param name="barcodeOrId">The barcode or product ID to search for</param>
        /// <returns>A DataRow containing the product information if found; null otherwise</returns>
        private DataRow SearchProductByBarcodeOrId(string barcodeOrId)
        {
            try
            {
                // Validate input
                if (string.IsNullOrWhiteSpace(barcodeOrId))
                {
                    MessageBox.Show("Please enter a barcode or product ID.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return null;
                }

                // Use parameterized query to prevent SQL injection
                string query = "SELECT ProductId, ProductName, UnitPrice FROM tbl_products WHERE Barcode = @searchValue OR ProductId = @productId";

                using (SqlConnection connection = new SqlConnection(_dbConnection.GetConnection()))
                {
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Add parameters to prevent SQL injection
                        command.Parameters.AddWithValue("@searchValue", barcodeOrId);
                        
                        // Try to parse as int for ProductId, use 0 if not possible
                        int.TryParse(barcodeOrId, out int productId);
                        command.Parameters.AddWithValue("@productId", productId);

                        DataTable dataTable = new DataTable();
                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        adapter.Fill(dataTable);

                        // Return the first row if found
                        if (dataTable.Rows.Count > 0)
                        {
                            return dataTable.Rows[0];
                        }
                        else
                        {
                            MessageBox.Show("Product not found.", "Search Result", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return null;
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        /// <summary>
        /// Adds a product to the cart DataGridView or increases quantity if product already exists
        /// </summary>
        /// <param name="productId">The product ID</param>
        /// <param name="productName">The product name</param>
        /// <param name="unitPrice">The unit price</param>
        private void AddProductToCart(int productId, string productName, decimal unitPrice)
        {
            try
            {
                // Check if product already exists in the cart
                bool productExists = false;
                int rowIndex = -1;

                for (int i = 0; i < dgvCart.Rows.Count; i++)
                {
                    if (dgvCart.Rows[i].Cells["ProductId"].Value != null &&
                        int.TryParse(dgvCart.Rows[i].Cells["ProductId"].Value.ToString(), out int existingId) &&
                        existingId == productId)
                    {
                        productExists = true;
                        rowIndex = i;
                        break;
                    }
                }

                if (productExists)
                {
                    // Increase quantity if product already exists
                    if (int.TryParse(dgvCart.Rows[rowIndex].Cells["Quantity"].Value.ToString(), out int currentQuantity))
                    {
                        dgvCart.Rows[rowIndex].Cells["Quantity"].Value = currentQuantity + 1;
                        
                        // Recalculate total
                        decimal total = unitPrice * (currentQuantity + 1);
                        dgvCart.Rows[rowIndex].Cells["Total"].Value = total;
                    }
                }
                else
                {
                    // Add new product to the cart with quantity 1
                    decimal total = unitPrice * 1;
                    dgvCart.Rows.Add(productId, productName, unitPrice, 1, total);
                }

                // Clear the search textbox for next search
                txtBarcodeSearch.Clear();
                txtBarcodeSearch.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding product to cart: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Calculates the total amount from all items in the cart and displays it in lblTotalAmount
        /// </summary>
        private void CalculateTotalAmount()
        {
            try
            {
                decimal totalAmount = 0m;

                // Loop through all rows in the DataGridView cart
                for (int i = 0; i < dgvCart.Rows.Count; i++)
                {
                    // Get the Total value from the "Total" column
                    if (dgvCart.Rows[i].Cells["Total"].Value != null)
                    {
                        if (decimal.TryParse(dgvCart.Rows[i].Cells["Total"].Value.ToString(), out decimal rowTotal))
                        {
                            totalAmount += rowTotal;
                        }
                    }
                }

                // Display the total amount in the label with currency formatting
                lblTotalAmount.Text = $"Total Amount: {totalAmount:C2}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error calculating total: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblTotalAmount.Text = "Total Amount: $0.00";
            }
        }

        /// <summary>
        /// Event handler for the Search button click
        /// </summary>
        private void BtnSearch_Click(object sender, EventArgs e)
        {
            string barcodeOrId = txtBarcodeSearch.Text.Trim();
            DataRow productData = SearchProductByBarcodeOrId(barcodeOrId);

            if (productData != null)
            {
                int productId = (int)productData["ProductId"];
                string productName = productData["ProductName"].ToString();
                decimal unitPrice = (decimal)productData["UnitPrice"];

                AddProductToCart(productId, productName, unitPrice);
                
                // Recalculate total after adding product
                CalculateTotalAmount();
            }
        }

        /// <summary>
        /// Event handler for Enter key in the search textbox
        /// </summary>
        private void TxtBarcodeSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Return)
            {
                e.Handled = true;
                BtnSearch_Click(sender, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Event handler for DataGridView cell value changed to recalculate totals
        /// </summary>
        private void DgvCart_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            // Only recalculate if the Quantity column was changed
            if (e.ColumnIndex >= 0 && dgvCart.Columns[e.ColumnIndex].Name == "Quantity" && e.RowIndex >= 0)
            {
                try
                {
                    // Get the unit price and new quantity
                    if (decimal.TryParse(dgvCart.Rows[e.RowIndex].Cells["UnitPrice"].Value?.ToString() ?? "0", out decimal unitPrice) &&
                        int.TryParse(dgvCart.Rows[e.RowIndex].Cells["Quantity"].Value?.ToString() ?? "0", out int quantity))
                    {
                        // Calculate and update the total for this row
                        decimal rowTotal = unitPrice * quantity;
                        dgvCart.Rows[e.RowIndex].Cells["Total"].Value = rowTotal;

                        // Recalculate the overall total
                        CalculateTotalAmount();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error updating quantity: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Event handler for the Pay button click - processes the complete transaction
        /// </summary>
        private void BtnPay_Click(object sender, EventArgs e)
        {
            // Validate that cart is not empty
            if (dgvCart.Rows.Count == 0)
            {
                MessageBox.Show("Cart is empty. Please add items before paying.", "Empty Cart", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Get total amount from label text
                string totalText = lblTotalAmount.Text.Replace("Total Amount: ", "").Replace("$", "").Trim();
                if (!decimal.TryParse(totalText, out decimal totalAmount))
                {
                    MessageBox.Show("Invalid total amount.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Insert transaction record and get the transaction ID
                int transactionId = InsertTransaction(totalAmount);
                
                if (transactionId == -1)
                {
                    MessageBox.Show("Failed to create transaction record.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Insert order items for each product in the cart
                if (!InsertOrderItems(transactionId))
                {
                    MessageBox.Show("Failed to insert order items.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Update product stock quantities
                if (!UpdateProductStock())
                {
                    MessageBox.Show("Failed to update product stock.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Clear the cart
                ClearCart();

                MessageBox.Show($"Transaction completed successfully!\nTransaction ID: {transactionId}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing payment: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Inserts a new transaction record into transactions_list table and returns the transaction ID
        /// </summary>
        /// <returns>The new transaction ID if successful; -1 otherwise</returns>
        private int InsertTransaction(decimal totalAmount)
        {
            try
            {
                string query = "INSERT INTO transactions_list (TransactionDate, TotalAmount) VALUES (@transactionDate, @totalAmount); SELECT SCOPE_IDENTITY();";

                using (SqlConnection connection = new SqlConnection(_dbConnection.GetConnection()))
                {
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        // Add parameters to prevent SQL injection
                        command.Parameters.AddWithValue("@transactionDate", DateTime.Now);
                        command.Parameters.AddWithValue("@totalAmount", totalAmount);

                        connection.Open();
                        
                        // Execute and get the new transaction ID
                        object result = command.ExecuteScalar();
                        if (result != null && int.TryParse(result.ToString(), out int transactionId))
                        {
                            return transactionId;
                        }
                        else
                        {
                            return -1;
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Database error inserting transaction: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return -1;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error inserting transaction: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return -1;
            }
        }

        /// <summary>
        /// Inserts order items from the cart into the orders_list table
        /// </summary>
        /// <param name="transactionId">The transaction ID to associate with the orders</param>
        /// <returns>True if all items were inserted successfully; false otherwise</returns>
        private bool InsertOrderItems(int transactionId)
        {
            try
            {
                string query = "INSERT INTO orders_list (TransactionId, ProductId, Quantity, UnitPrice, Total) VALUES (@transactionId, @productId, @quantity, @unitPrice, @total)";

                using (SqlConnection connection = new SqlConnection(_dbConnection.GetConnection()))
                {
                    connection.Open();

                    // Loop through all rows in the cart and insert each one
                    for (int i = 0; i < dgvCart.Rows.Count; i++)
                    {
                        using (SqlCommand command = new SqlCommand(query, connection))
                        {
                            // Extract data from the current row
                            int productId = (int)dgvCart.Rows[i].Cells["ProductId"].Value;
                            int quantity = (int)dgvCart.Rows[i].Cells["Quantity"].Value;
                            decimal unitPrice = (decimal)dgvCart.Rows[i].Cells["UnitPrice"].Value;
                            decimal total = (decimal)dgvCart.Rows[i].Cells["Total"].Value;

                            // Add parameters to prevent SQL injection
                            command.Parameters.AddWithValue("@transactionId", transactionId);
                            command.Parameters.AddWithValue("@productId", productId);
                            command.Parameters.AddWithValue("@quantity", quantity);
                            command.Parameters.AddWithValue("@unitPrice", unitPrice);
                            command.Parameters.AddWithValue("@total", total);

                            // Execute the insert
                            if (command.ExecuteNonQuery() <= 0)
                            {
                                return false;
                            }

                            // Clear parameters for the next iteration
                            command.Parameters.Clear();
                        }
                    }

                    return true;
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Database error inserting order items: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error inserting order items: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>
        /// Updates the product stock quantity in tbl_products table
        /// </summary>
        /// <returns>True if all updates were successful; false otherwise</returns>
        private bool UpdateProductStock()
        {
            try
            {
                string query = "UPDATE tbl_products SET Quantity = Quantity - @quantity WHERE ProductId = @productId";

                using (SqlConnection connection = new SqlConnection(_dbConnection.GetConnection()))
                {
                    connection.Open();

                    // Loop through all rows in the cart and update stock for each product
                    for (int i = 0; i < dgvCart.Rows.Count; i++)
                    {
                        using (SqlCommand command = new SqlCommand(query, connection))
                        {
                            // Extract product ID and quantity from the current row
                            int productId = (int)dgvCart.Rows[i].Cells["ProductId"].Value;
                            int quantity = (int)dgvCart.Rows[i].Cells["Quantity"].Value;

                            // Add parameters to prevent SQL injection
                            command.Parameters.AddWithValue("@productId", productId);
                            command.Parameters.AddWithValue("@quantity", quantity);

                            // Execute the update
                            int rowsAffected = command.ExecuteNonQuery();
                            if (rowsAffected <= 0)
                            {
                                return false;
                            }

                            // Clear parameters for the next iteration
                            command.Parameters.Clear();
                        }
                    }

                    return true;
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Database error updating stock: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating stock: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>
        /// Clears all items from the cart DataGridView and resets the total
        /// </summary>
        private void ClearCart()
        {
            try
            {
                dgvCart.Rows.Clear();
                lblTotalAmount.Text = "Total Amount: $0.00";
                txtBarcodeSearch.Clear();
                txtBarcodeSearch.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error clearing cart: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InitializeComponent()
        {
            lblBarcodeSearch = new Label();
            txtBarcodeSearch = new TextBox();
            btnSearch = new Button();
            dgvCart = new DataGridView();
            lblTotalAmount = new Label();
            btnPay = new Button();

            SuspendLayout();

            // lblBarcodeSearch
            lblBarcodeSearch.AutoSize = true;
            lblBarcodeSearch.Location = new Point(20, 20);
            lblBarcodeSearch.Name = "lblBarcodeSearch";
            lblBarcodeSearch.Size = new Size(120, 20);
            lblBarcodeSearch.TabIndex = 0;
            lblBarcodeSearch.Text = "Barcode/Product ID:";

            // txtBarcodeSearch
            txtBarcodeSearch.Location = new Point(150, 17);
            txtBarcodeSearch.Name = "txtBarcodeSearch";
            txtBarcodeSearch.Size = new Size(300, 27);
            txtBarcodeSearch.TabIndex = 1;
            txtBarcodeSearch.KeyPress += TxtBarcodeSearch_KeyPress;

            // btnSearch
            btnSearch.Location = new Point(460, 17);
            btnSearch.Name = "btnSearch";
            btnSearch.Size = new Size(80, 27);
            btnSearch.TabIndex = 2;
            btnSearch.Text = "Search";
            btnSearch.UseVisualStyleBackColor = true;
            btnSearch.Click += BtnSearch_Click;

            // dgvCart
            dgvCart.AllowUserToAddRows = false;
            dgvCart.AllowUserToDeleteRows = true;
            dgvCart.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvCart.Location = new Point(20, 60);
            dgvCart.Name = "dgvCart";
            dgvCart.Size = new Size(960, 420);
            dgvCart.TabIndex = 3;
            dgvCart.CellValueChanged += DgvCart_CellValueChanged;

            // lblTotalAmount
            lblTotalAmount.AutoSize = true;
            lblTotalAmount.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblTotalAmount.Location = new Point(20, 490);
            lblTotalAmount.Name = "lblTotalAmount";
            lblTotalAmount.Size = new Size(200, 25);
            lblTotalAmount.TabIndex = 4;
            lblTotalAmount.Text = "Total Amount: $0.00";

            // btnPay
            btnPay.BackColor = Color.Green;
            btnPay.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnPay.ForeColor = Color.White;
            btnPay.Location = new Point(880, 520);
            btnPay.Name = "btnPay";
            btnPay.Size = new Size(100, 40);
            btnPay.TabIndex = 5;
            btnPay.Text = "Pay";
            btnPay.UseVisualStyleBackColor = false;
            btnPay.Click += BtnPay_Click;

            // MainForm
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1000, 600);
            Controls.Add(lblBarcodeSearch);
            Controls.Add(txtBarcodeSearch);
            Controls.Add(btnSearch);
            Controls.Add(dgvCart);
            Controls.Add(lblTotalAmount);
            Controls.Add(btnPay);
            Name = "MainForm";
            Text = "POS System - Main";
            Load += MainForm_Load;
            
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
