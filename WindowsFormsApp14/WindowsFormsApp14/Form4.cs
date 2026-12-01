using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp14
{
    public partial class Form4 : Form
    {
        string connectionString = "Data Source=DESKTOP-VCECTM3;Initial Catalog=Shoes;Integrated Security=True";
        private int userId;
        private string userName, userRole;
        private DataGridView grid;
        private Label lblTotal;

        public Form4(int userId, string userName, string userRole)
        {
            this.userId = userId;
            this.userName = userName;
            this.userRole = userRole;
            BuildUI();
            this.Load += (s, e) => RefreshGrid();
        }

        private void BuildUI()
        {
            this.Text = "Оформление заказа";
            this.Size = new Size(820, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = new Font("Calibri", 10f);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 90, BackColor = ColorTranslator.FromHtml("#D2F6E7") };
            this.Controls.Add(bottom);

            lblTotal = new Label { Text = "Итого: 0 ₽", Font = new Font("Calibri", 14f, FontStyle.Bold), ForeColor = ColorTranslator.FromHtml("#70B2AF"), AutoSize = true, Location = new Point(20, 30) };
            bottom.Controls.Add(lblTotal);

            var btnPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 460,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 27, 20, 0),
                WrapContents = false
            };
            bottom.Controls.Add(btnPanel);

            var btnConfirm = new Button { Text = "Подтвердить заказ", Size = new Size(180, 35), BackColor = Color.DarkGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(10, 0, 0, 0) };
            btnConfirm.Click += BtnConfirm_Click;
            btnPanel.Controls.Add(btnConfirm);

            var btnRemove = new Button { Text = "Удалить", Size = new Size(120, 35), BackColor = Color.OrangeRed, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(10, 0, 0, 0) };
            btnRemove.Click += (s, e) =>
            {
                if (grid.SelectedRows.Count == 0) { MessageBox.Show("Выберите товар для удаления."); return; }
                OrderCart.Remove(OrderCart.Items[grid.SelectedRows[0].Index]);
                RefreshGrid();
            };
            btnPanel.Controls.Add(btnRemove);

            var btnCancel = new Button { Text = "Отмена", Size = new Size(100, 35), BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(10, 0, 0, 0) };
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            btnPanel.Controls.Add(btnCancel);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None
            };
            this.Controls.Add(grid);
        }

        private void RefreshGrid()
        {
            grid.Rows.Clear(); grid.Columns.Clear();
            grid.Columns.Add("Product", "Товар");
            grid.Columns.Add("Size", "Размер");
            grid.Columns.Add("Quantity", "Кол-во");
            grid.Columns.Add("Total", "Сумма");

            foreach (var it in OrderCart.Items)
                grid.Rows.Add(it.ProductName, it.SizeName, it.Quantity, it.TotalPrice.ToString("C"));

            lblTotal.Text = $"Итого: {OrderCart.Total():C}";
        }

        private void BtnConfirm_Click(object sender, EventArgs e)
        {
            if (OrderCart.Items.Count == 0) { MessageBox.Show("Корзина пуста."); return; }

            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        var maxOrderIdCmd = new SqlCommand("SELECT ISNULL(MAX(id_order), 0) + 1 FROM orders", conn, trans);
                        int orderId = Convert.ToInt32(maxOrderIdCmd.ExecuteScalar());

                        var orderCmd = new SqlCommand("INSERT INTO orders (id_order, order_date, id_user) VALUES (@oid, GETDATE(), @uid)", conn, trans);
                        orderCmd.Parameters.AddWithValue("@oid", orderId);
                        orderCmd.Parameters.AddWithValue("@uid", userId);
                        orderCmd.ExecuteNonQuery();

                        var maxItemIdCmd = new SqlCommand("SELECT ISNULL(MAX(id_order_item), 0) FROM order_items", conn, trans);
                        int nextItemId = Convert.ToInt32(maxItemIdCmd.ExecuteScalar()) + 1;

                        foreach (var it in OrderCart.Items)
                        {
                            var check = new SqlCommand("SELECT quantity_available FROM stock_items WHERE id_product=@pid AND id_size=@sid", conn, trans);
                            check.Parameters.AddWithValue("@pid", it.ProductId);
                            check.Parameters.AddWithValue("@sid", it.IdSize);
                            object result = check.ExecuteScalar();
                            int avail = result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;

                            if (avail < it.Quantity)
                            {
                                MessageBox.Show($"Недостаточно товара: {it.ProductName} (размер {it.SizeName}). Доступно: {avail}");
                                trans.Rollback();
                                return;
                            }

                            var itemCmd = new SqlCommand(@"INSERT INTO order_items (id_order_item, id_order, id_product, id_size, quantity, price) 
                                                           VALUES (@oiid, @oid, @pid, @sid, @qty, @price)", conn, trans);
                            itemCmd.Parameters.AddWithValue("@oiid", nextItemId);
                            itemCmd.Parameters.AddWithValue("@oid", orderId);
                            itemCmd.Parameters.AddWithValue("@pid", it.ProductId);
                            itemCmd.Parameters.AddWithValue("@sid", it.IdSize);
                            itemCmd.Parameters.AddWithValue("@qty", it.Quantity);
                            itemCmd.Parameters.AddWithValue("@price", it.Price);
                            itemCmd.ExecuteNonQuery();

                            nextItemId++;

                            var updateCmd = new SqlCommand("UPDATE stock_items SET quantity_available = quantity_available - @qty WHERE id_product=@pid AND id_size=@sid", conn, trans);
                            updateCmd.Parameters.AddWithValue("@qty", it.Quantity);
                            updateCmd.Parameters.AddWithValue("@pid", it.ProductId);
                            updateCmd.Parameters.AddWithValue("@sid", it.IdSize);
                            updateCmd.ExecuteNonQuery();
                        }

                        trans.Commit();
                        MessageBox.Show($"Заказ №{orderId} успешно оформлен!\nДата: {DateTime.Now:dd.MM.yyyy HH:mm}", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        OrderCart.Clear();
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        MessageBox.Show("Ошибка оформления: " + ex.Message);
                    }
                }
            }
        }
    }
}