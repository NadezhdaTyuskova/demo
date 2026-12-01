using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp14
{
    public partial class Form3 : Form
    {
        string connectionString = "Data Source=DESKTOP-VCECTM3;Initial Catalog=Shoes;Integrated Security=True";
        private int productId;
        private int userId;
        private string userName, userRole;

        private PictureBox pictureBox;
        // ИЗМЕНЕНИЕ: Добавлена переменная lblSizeHint
        private Label lblName, lblManufacturer, lblCategory, lblComposition, lblDescription, lblPrice, lblOldPrice, lblAvailable, lblCartInfo, lblSizeHint;
        private ComboBox cbSizes;
        private NumericUpDown numQuantity;
        private Button btnAddToCart, btnCheckout;
        private decimal currentFinalPrice;

        private Dictionary<int, Tuple<string, int>> sizeAvailability = new Dictionary<int, Tuple<string, int>>();

        public Form3(int productId, int userId, string fullName, string role)
        {
            this.productId = productId;
            this.userId = userId;
            this.userName = fullName;
            this.userRole = role;
            BuildUI();
            this.Load += (s, e) => LoadProductData();
        }

        private Label MkLabel(int x, int y, string text, float size, FontStyle style) => new Label { Location = new Point(x, y), AutoSize = true, Text = text, Font = new Font("Calibri", size, style) };

        private void BuildUI()
        {
            this.Text = "Информация о товаре";
            this.Size = new Size(940, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;

            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20), AutoScroll = true };
            this.Controls.Add(content);

            pictureBox = new PictureBox { Location = new Point(20, 20), Size = new Size(280, 280), SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle };
            content.Controls.Add(pictureBox);

            // ИЗМЕНЕНИЕ: Ограничиваем ширину для наименования
            lblName = MkLabel(320, 20, "Наименование: —", 14f, FontStyle.Bold);
            lblName.MaximumSize = new Size(580, 0);
            content.Controls.Add(lblName);

            lblManufacturer = MkLabel(320, 55, "Производитель: —", 11f, FontStyle.Regular); content.Controls.Add(lblManufacturer);
            lblCategory = MkLabel(320, 85, "Категория: —", 11f, FontStyle.Regular); content.Controls.Add(lblCategory);
            lblPrice = MkLabel(320, 115, "Цена: —", 14f, FontStyle.Bold); content.Controls.Add(lblPrice);
            lblOldPrice = MkLabel(320, 150, "", 11f, FontStyle.Strikeout); lblOldPrice.ForeColor = Color.Gray; content.Controls.Add(lblOldPrice);

            // ИЗМЕНЕНИЕ: Выносим в отдельную переменную для управления позицией
            lblSizeHint = MkLabel(320, 185, "Размерный ряд: см. доступные размеры ниже", 11f, FontStyle.Regular);
            content.Controls.Add(lblSizeHint);

            lblComposition = MkLabel(20, 320, "Состав: —", 11f, FontStyle.Regular); content.Controls.Add(lblComposition);

            var orderPanel = new Panel { Location = new Point(20, 380), Size = new Size(860, 170), BackColor = ColorTranslator.FromHtml("#D2F6E7"), BorderStyle = BorderStyle.FixedSingle };
            content.Controls.Add(orderPanel);

            orderPanel.Controls.Add(MkLabel(20, 20, "Размер:", 11f, FontStyle.Bold));
            cbSizes = new ComboBox { Location = new Point(100, 18), Size = new Size(200, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            cbSizes.SelectedIndexChanged += (s, e) => UpdateAvailableQuantity();
            orderPanel.Controls.Add(cbSizes);

            lblAvailable = MkLabel(320, 22, "", 10f, FontStyle.Regular);
            orderPanel.Controls.Add(lblAvailable);

            orderPanel.Controls.Add(MkLabel(20, 62, "Количество:", 11f, FontStyle.Bold));
            numQuantity = new NumericUpDown { Location = new Point(130, 60), Size = new Size(80, 25), Minimum = 1, Maximum = 1, Value = 1 };
            orderPanel.Controls.Add(numQuantity);

            btnAddToCart = new Button { Text = "Добавить в заказ", Location = new Point(20, 110), Size = new Size(180, 35), BackColor = ColorTranslator.FromHtml("#70B2AF"), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnAddToCart.Click += BtnAddToCart_Click;
            orderPanel.Controls.Add(btnAddToCart);

            btnCheckout = new Button { Text = "Перейти к оформлению", Location = new Point(220, 110), Size = new Size(200, 35), BackColor = Color.DarkGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnCheckout.Click += (s, e) => {
                if (OrderCart.Items.Count == 0) { MessageBox.Show("Заказ пуст."); return; }
                var f = new Form4(userId, userName, userRole);
                if (f.ShowDialog(this) == DialogResult.OK) { this.DialogResult = DialogResult.OK; this.Close(); }
            };
            orderPanel.Controls.Add(btnCheckout);

            var btnCancel = new Button { Text = "Отмена", Location = new Point(440, 110), Size = new Size(100, 35), BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnCancel.Click += (s, e) => this.Close();
            orderPanel.Controls.Add(btnCancel);

            lblCartInfo = MkLabel(560, 118, "", 10f, FontStyle.Bold); lblCartInfo.ForeColor = ColorTranslator.FromHtml("#70B2AF");
            orderPanel.Controls.Add(lblCartInfo);
            lblCartInfo.Text = $"В заказе: {OrderCart.Count} шт.";

            if (userRole == "Гость")
            {
                btnAddToCart.Enabled = false; btnCheckout.Enabled = false; numQuantity.Enabled = false; cbSizes.Enabled = false;
                lblAvailable.Text = "Для заказа необходимо войти."; lblAvailable.ForeColor = Color.Red;
            }
        }

        private void LoadProductData()
        {
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string q = @"
                        SELECT p.product_name, p.image, p.composition, p.description, p.price,
                               m.manufacturer_name, c.category_name,
                               CASE WHEN EXISTS (
                                    SELECT 1 FROM orders o INNER JOIN order_items oi ON o.id_order = oi.id_order
                                    WHERE oi.id_product = p.id_products AND o.order_date >= DATEADD(month, -1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
                                      AND o.order_date < DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
                               ) THEN 0 ELSE 1 END AS apply_discount
                        FROM products p
                        LEFT JOIN manufacturers m ON p.id_manufacturer = m.id_manufacturer
                        LEFT JOIN subcategories s ON p.id_subcategory = s.id_subcategory
                        LEFT JOIN categories c ON s.id_category = c.id_category
                        WHERE p.id_products = @id";

                    using (var cmd = new SqlCommand(q, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", productId);
                        using (var r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) return;
                            lblName.Text = "Наименование: " + r["product_name"].ToString().Trim();

                            // ИЗМЕНЕНИЕ: Динамический сдвиг элементов ниже наименования
                            int currentY = lblName.Bottom + 5;
                            lblManufacturer.Location = new Point(320, currentY); currentY += lblManufacturer.Height + 5;
                            lblCategory.Location = new Point(320, currentY); currentY += lblCategory.Height + 5;
                            lblPrice.Location = new Point(320, currentY); currentY += lblPrice.Height + 5;

                            if (r["apply_discount"] != DBNull.Value && Convert.ToInt32(r["apply_discount"]) == 1)
                            {
                                lblOldPrice.Location = new Point(320, currentY); currentY += lblOldPrice.Height + 5;
                            }
                            lblSizeHint.Location = new Point(320, currentY);

                            lblManufacturer.Text = "Производитель: " + (r["manufacturer_name"] != DBNull.Value ? r["manufacturer_name"].ToString().Trim() : "Неизвестно");
                            lblCategory.Text = "Категория: " + (r["category_name"] != DBNull.Value ? r["category_name"].ToString().Trim() : "Без категории");
                            lblComposition.Text = "Состав: " + (r["composition"] != DBNull.Value ? r["composition"].ToString().Trim() : "не указан");

                            decimal price = Convert.ToDecimal(r["price"]);
                            bool applyDisc = r["apply_discount"] != DBNull.Value && Convert.ToInt32(r["apply_discount"]) == 1;
                            currentFinalPrice = applyDisc ? price * 0.75m : price;
                            lblPrice.Text = "Цена: " + currentFinalPrice.ToString("C");
                            if (applyDisc) { lblPrice.ForeColor = Color.Red; lblOldPrice.Text = "Старая цена: " + price.ToString("C"); }

                            string img = r["image"] != DBNull.Value ? r["image"].ToString() : "";
                            if (!string.IsNullOrEmpty(img) && System.IO.File.Exists(img)) pictureBox.Image = Image.FromFile(img);
                        }
                    }

                    var sizesCmd = new SqlCommand(@"
                        SELECT s.id_size, s.size_value, si.quantity_available 
                        FROM stock_items si 
                        INNER JOIN sizes s ON si.id_size = s.id_size 
                        WHERE si.id_product = @id AND si.quantity_available > 0 
                        ORDER BY s.size_value", conn);
                    sizesCmd.Parameters.AddWithValue("@id", productId);

                    sizeAvailability.Clear();
                    cbSizes.Items.Clear();
                    using (var r = sizesCmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int idSize = Convert.ToInt32(r["id_size"]);
                            string sizeName = r["size_value"].ToString().Trim();
                            int qty = Convert.ToInt32(r["quantity_available"]);
                            sizeAvailability[idSize] = Tuple.Create(sizeName, qty);
                            cbSizes.Items.Add(new SizeItem { Id = idSize, Name = sizeName });
                        }
                    }
                    if (cbSizes.Items.Count > 0) cbSizes.SelectedIndex = 0;
                    else { lblAvailable.Text = "Нет в наличии"; lblAvailable.ForeColor = Color.Red; btnAddToCart.Enabled = false; }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void UpdateAvailableQuantity()
        {
            if (cbSizes.SelectedItem is SizeItem item && sizeAvailability.TryGetValue(item.Id, out var data))
            {
                lblAvailable.Text = $"Доступно: {data.Item2} шт.";
                numQuantity.Maximum = Math.Max(1, data.Item2);
                if (numQuantity.Value > data.Item2) numQuantity.Value = data.Item2;
            }
        }

        private void BtnAddToCart_Click(object sender, EventArgs e)
        {
            if (!(cbSizes.SelectedItem is SizeItem sizeItem)) return;
            int qty = (int)numQuantity.Value;
            OrderCart.Add(new CartItem
            {
                ProductId = productId,
                IdSize = sizeItem.Id,
                SizeName = sizeItem.Name,
                ProductName = lblName.Text.Replace("Наименование: ", ""),
                ManufacturerName = lblManufacturer.Text.Replace("Производитель: ", ""),
                Quantity = qty,
                Price = currentFinalPrice
            });
            MessageBox.Show("Товар добавлен в корзину!");
            lblCartInfo.Text = $"В заказе: {OrderCart.Count} шт.";
        }
    }

    public class SizeItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public override string ToString() => Name;
    }
}