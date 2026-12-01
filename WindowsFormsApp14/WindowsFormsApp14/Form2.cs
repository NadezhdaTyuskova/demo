using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WindowsFormsApp14
{
    public partial class Form2 : Form
    {
        string connectionString = "Data Source=DESKTOP-VCECTM3;Initial Catalog=Shoes;Integrated Security=True";
        int userId;
        string userName;
        string userRole;

        private FlowLayoutPanel flowLayoutPanel;
        private Panel sortPanel;
        private ComboBox cbSort;
        private ComboBox cbCategory;
        private Button btnCart;
        private TextBox txtSearch;

        private static readonly Color MainBackground = Color.White;
        private static readonly Color AdditionalBackground = ColorTranslator.FromHtml("#D2F6E7");
        private static readonly Color AccentColor = ColorTranslator.FromHtml("#70B2AF");
        private static readonly Color LowStockColor = ColorTranslator.FromHtml("#FF8080");
        private const string FontFamilyName = "Calibri";

        public Form2(int userId, string full_name, string role)
        {
            InitializeComponent();
            this.userId = userId;
            this.userName = full_name;
            this.userRole = role;
            this.Load += Form2_Load;
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            this.Text = "Список товаров";
            this.Size = new Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = MainBackground;
            this.Font = new Font(FontFamilyName, 10f, FontStyle.Regular);

            Panel headerPanel = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = AdditionalBackground, Padding = new Padding(15, 10, 15, 10) };

            Label lblTitle = new Label { Text = "Чудо-обувь", Font = new Font(FontFamilyName, 18f, FontStyle.Bold), ForeColor = AccentColor, AutoSize = true, Location = new Point(15, 30) };
            headerPanel.Controls.Add(lblTitle);

            Label lblUser = new Label { Text = userName, Font = new Font(FontFamilyName, 10.5f), ForeColor = AccentColor, AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Width = 350, Height = 25, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            headerPanel.Controls.Add(lblUser);

            btnCart = new Button { Name = "btnCart", Text = "Корзина", Font = new Font(FontFamilyName, 9.5f), Size = new Size(120, 28), BackColor = AccentColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnCart.FlatAppearance.BorderSize = 0;
            btnCart.Click += (s, ev) =>
            {
                if (OrderCart.Items.Count == 0) { MessageBox.Show("Корзина пуста."); return; }
                var f = new Form4(userId, userName, userRole);
                if (f.ShowDialog(this) == DialogResult.OK) RefreshProducts();
                UpdateCartButtonText();
            };
            headerPanel.Controls.Add(btnCart);

            Button btnBack = new Button { Text = "Назад", Font = new Font(FontFamilyName, 9.5f), Size = new Size(80, 28), BackColor = AccentColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.Click += (s, ev) => { var login = Application.OpenForms.OfType<Form1>().FirstOrDefault(); if (login != null) login.Show(); else new Form1().Show(); this.Close(); };
            headerPanel.Controls.Add(btnBack);

            Action updateHeaderPositions = () =>
            {
                lblUser.Location = new Point(headerPanel.ClientSize.Width - lblUser.Width - 20, 10);
                btnCart.Location = new Point(headerPanel.ClientSize.Width - btnBack.Width - btnCart.Width - 28, 40);
                btnBack.Location = new Point(headerPanel.ClientSize.Width - btnBack.Width - 20, 40);
            };
            headerPanel.SizeChanged += (s, ev) => updateHeaderPositions();
            updateHeaderPositions();

            sortPanel = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = MainBackground, Padding = new Padding(15, 10, 15, 10) };
            sortPanel.Controls.Add(new Label { Text = "Сортировка:", Font = new Font(FontFamilyName, 10f), AutoSize = true, Location = new Point(15, 15) });

            cbSort = new ComboBox { Font = new Font(FontFamilyName, 10f), DropDownStyle = ComboBoxStyle.DropDownList, Size = new Size(160, 25), Location = new Point(100, 12) };
            cbSort.Items.AddRange(new object[] { "По умолчанию", "Цена: по возрастанию", "Цена: по убыванию" });
            cbSort.SelectedIndex = 0;
            sortPanel.Controls.Add(cbSort);

            sortPanel.Controls.Add(new Label { Text = "Категория:", Font = new Font(FontFamilyName, 10f), AutoSize = true, Location = new Point(290, 15) });
            cbCategory = new ComboBox { Font = new Font(FontFamilyName, 10f), DropDownStyle = ComboBoxStyle.DropDownList, Size = new Size(180, 25), Location = new Point(375, 12) };
            sortPanel.Controls.Add(cbCategory);

            sortPanel.Controls.Add(new Label { Text = "Поиск:", Font = new Font(FontFamilyName, 10f), AutoSize = true, Location = new Point(580, 15) });
            txtSearch = new TextBox { Font = new Font(FontFamilyName, 10f), Size = new Size(250, 25), Location = new Point(635, 12) };
            txtSearch.TextChanged += (s, ev) => RefreshProducts();
            sortPanel.Controls.Add(txtSearch);

            LoadCategories();

            cbSort.SelectedIndexChanged += (s, ev) => RefreshProducts();
            cbCategory.SelectedIndexChanged += (s, ev) => RefreshProducts();

            if (userRole == "Гость" || string.IsNullOrEmpty(userRole)) sortPanel.Visible = false;

            flowLayoutPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = MainBackground, Padding = new Padding(15) };
            flowLayoutPanel.SizeChanged += (s, ev) => { foreach (Control ctrl in flowLayoutPanel.Controls) if (ctrl is Panel card) card.Width = flowLayoutPanel.ClientSize.Width - 40; };

            this.Controls.Add(flowLayoutPanel);
            this.Controls.Add(sortPanel);
            this.Controls.Add(headerPanel);
            this.Activated += (s, ev) => UpdateCartButtonText();

            RefreshProducts();
            UpdateCartButtonText();
        }

        private void UpdateCartButtonText() => btnCart.Text = OrderCart.Count > 0 ? $"Корзина ({OrderCart.Count})" : "Корзина";

        private void RefreshProducts()
        {
            if (flowLayoutPanel == null) return;

            flowLayoutPanel.Controls.Clear();

            int sortType = cbSort.SelectedIndex;
            string cat = cbCategory.SelectedItem?.ToString() ?? "Все категории";
            string searchText = txtSearch != null ? txtSearch.Text.Trim() : "";

            LoadProducts(sortType, cat == "Все категории" ? "" : cat, searchText);
        }

        private void LoadCategories()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    SqlCommand command = new SqlCommand("SELECT DISTINCT category_name FROM categories WHERE category_name IS NOT NULL ORDER BY category_name", connection);
                    SqlDataReader reader = command.ExecuteReader();
                    cbCategory.Items.Add("Все категории");
                    while (reader.Read()) cbCategory.Items.Add(reader["category_name"].ToString().Trim());
                    reader.Close();
                }
                cbCategory.SelectedIndex = 0;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка категорий: " + ex.Message); }
        }

        private void LoadProducts(int sortType = 0, string categoryFilter = "", string searchText = "")
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    string orderByClause = "ORDER BY p.id_products";
                    if (sortType == 1) orderByClause = "ORDER BY p.price ASC";
                    else if (sortType == 2) orderByClause = "ORDER BY p.price DESC";

                    string whereClause = "";
                    if (!string.IsNullOrEmpty(categoryFilter) && !string.IsNullOrEmpty(searchText))
                        whereClause = "WHERE c.category_name = @categoryName AND (p.product_name LIKE @search OR p.description LIKE @search)";
                    else if (!string.IsNullOrEmpty(categoryFilter))
                        whereClause = "WHERE c.category_name = @categoryName";
                    else if (!string.IsNullOrEmpty(searchText))
                        whereClause = "WHERE (p.product_name LIKE @search OR p.description LIKE @search)";

                    string query = $@"
                        SELECT p.id_products, p.product_name, p.image, p.composition, p.description, p.price, 
                               m.manufacturer_name, c.category_name,
                               (SELECT ISNULL(SUM(quantity_available), 0) FROM stock_items WHERE id_product = p.id_products) AS total_quantity,
                               CASE WHEN EXISTS (
                                    SELECT 1 FROM orders o 
                                    INNER JOIN order_items oi ON o.id_order = oi.id_order
                                    WHERE oi.id_product = p.id_products 
                                      AND o.order_date >= DATEADD(month, -1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
                                      AND o.order_date < DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
                               ) THEN 0 ELSE 1 END AS apply_discount
                        FROM products p
                        LEFT JOIN manufacturers m ON p.id_manufacturer = m.id_manufacturer
                        LEFT JOIN subcategories s ON p.id_subcategory = s.id_subcategory
                        LEFT JOIN categories c ON s.id_category = c.id_category
                        {whereClause}
                        {orderByClause}";

                    SqlCommand command = new SqlCommand(query, connection);

                    if (!string.IsNullOrEmpty(categoryFilter))
                        command.Parameters.AddWithValue("@categoryName", categoryFilter);

                    if (!string.IsNullOrEmpty(searchText))
                        command.Parameters.AddWithValue("@search", $"%{searchText}%");

                    SqlDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        int id = Convert.ToInt32(reader["id_products"]);
                        string product_name = reader["product_name"].ToString().Trim();
                        string m_name = reader["manufacturer_name"] != DBNull.Value ? reader["manufacturer_name"].ToString().Trim() : "Неизвестно";
                        string c_name = reader["category_name"] != DBNull.Value ? reader["category_name"].ToString().Trim() : "Без категории";
                        string comp = reader["composition"] != DBNull.Value ? reader["composition"].ToString().Trim() : "";
                        decimal price = Convert.ToDecimal(reader["price"]);
                        int qty = Convert.ToInt32(reader["total_quantity"]);
                        bool applyDisc = Convert.ToInt32(reader["apply_discount"]) == 1;
                        decimal finalPrice = applyDisc ? price * 0.75m : price;

                        flowLayoutPanel.Controls.Add(CreateProductCard(id, product_name, m_name, c_name, comp, finalPrice, applyDisc, reader["image"], qty));
                    }
                    reader.Close();
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки товаров: " + ex.Message); }
        }

        private Panel CreateProductCard(int id, string name, string manufacturer, string category, string composition, decimal price, bool applyDiscount, object image, int quantity)
        {
            Panel card = new Panel { Width = flowLayoutPanel.ClientSize.Width - 40, Height = 160, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(10, 10, 10, 15), BackColor = quantity <= 3 ? LowStockColor : MainBackground };

            PictureBox pictureBox = new PictureBox { Size = new Size(140, 140), Location = new Point(10, 10), SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle };
            if (image != DBNull.Value && image != null && System.IO.File.Exists(image.ToString())) pictureBox.Image = Image.FromFile(image.ToString());
            else { string def = System.IO.Path.Combine(Application.StartupPath, "picture.png"); if (System.IO.File.Exists(def)) pictureBox.Image = Image.FromFile(def); }

            card.Controls.Add(pictureBox);

            // ИЗМЕНЕНИЕ: Добавлено MaximumSize, чтобы длинное название переносилось на новую строку
            Label lblName = new Label
            {
                Text = $"{manufacturer} | {name}",
                Font = new Font(FontFamilyName, 14f),
                Location = new Point(160, 15),
                AutoSize = true,
                BackColor = Color.Transparent,
                MaximumSize = new Size(card.Width - 360, 0)
            };
            card.Controls.Add(lblName);

            card.Controls.Add(new Label { Text = $"Категория: {category}", Font = new Font(FontFamilyName, 10f), Location = new Point(160, 50), AutoSize = true, BackColor = Color.Transparent });
            card.Controls.Add(new Label { Text = $"Количество: {(quantity > 5 ? "много" : "мало")}", Font = new Font(FontFamilyName, 10f), Location = new Point(160, 75), AutoSize = true, BackColor = Color.Transparent });
            card.Controls.Add(new Label { Text = $"Состав: {(composition.Length > 50 ? composition.Substring(0, 50) + "..." : composition)}", Font = new Font(FontFamilyName, 10f), Location = new Point(160, 100), AutoSize = true, BackColor = Color.Transparent });

            Label lblPrice = new Label { Font = new Font(FontFamilyName, 14f, FontStyle.Bold), AutoSize = true, BackColor = Color.Transparent, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            if (applyDiscount)
            {
                lblPrice.Text = $"{price:C}"; lblPrice.ForeColor = Color.Red;
                Label lblOld = new Label { Text = $"{(price / 0.75m):C}", Font = new Font(FontFamilyName, 10f, FontStyle.Strikeout), AutoSize = true, BackColor = Color.Transparent, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(card.Width - 180, 35) };
                card.Controls.Add(lblOld);
            }
            else { lblPrice.Text = $"{price:C}"; lblPrice.ForeColor = Color.Black; }
            lblPrice.Location = new Point(card.Width - 180, 60);
            card.Controls.Add(lblPrice);

            AttachClickRecursive(card, (s, ev) => {
                var details = new Form3(id, userId, userName, userRole);
                details.FormClosed += (a, b) => { RefreshProducts(); UpdateCartButtonText(); };
                details.Show();
            });
            return card;
        }

        private void AttachClickRecursive(Control parent, EventHandler handler)
        {
            parent.Cursor = Cursors.Hand; parent.Click += handler;
            foreach (Control child in parent.Controls) AttachClickRecursive(child, handler);
        }
    }

    public class CartItem
    {
        public int ProductId { get; set; }
        public int IdSize { get; set; }
        public string ProductName { get; set; }
        public string ManufacturerName { get; set; }
        public string SizeName { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal TotalPrice => Price * Quantity;
    }

    public static class OrderCart
    {
        private static readonly List<CartItem> _items = new List<CartItem>();
        public static List<CartItem> Items => _items;
        public static void Add(CartItem item)
        {
            var existing = _items.FirstOrDefault(i => i.ProductId == item.ProductId && i.IdSize == item.IdSize);
            if (existing != null) existing.Quantity += item.Quantity;
            else _items.Add(item);
        }
        public static void Remove(CartItem item) => _items.Remove(item);
        public static void Clear() => _items.Clear();
        public static decimal Total() => _items.Sum(i => i.TotalPrice);
        public static int Count => _items.Sum(i => i.Quantity);
    }
}