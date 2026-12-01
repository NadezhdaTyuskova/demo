using System;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WindowsFormsApp14
{
    public partial class Form1 : Form
    {
        string connectionString = "Data Source=DESKTOP-VCECTM3;Initial Catalog=Shoes;Integrated Security=True";

        public Form1()
        {
            InitializeComponent();
            this.Text = "Авторизация";
            this.Font = new Font("Calibri", 12F, FontStyle.Regular);

            if (textBox1 != null) textBox1.Font = new Font("Calibri", 12F);
            if (button1 != null) button1.Font = new Font("Calibri", 12F);
            if (button2 != null) button2.Font = new Font("Calibri", 12F);

            Color mainBg = ColorTranslator.FromHtml("#FFFFFF");
            Color secondaryBg = ColorTranslator.FromHtml("#D2F6E7");
            Color accentColor = ColorTranslator.FromHtml("#70B2AF");

            this.BackColor = mainBg;

            if (button1 != null)
            {
                button1.BackColor = accentColor;
                button1.ForeColor = Color.White;
                button1.FlatStyle = FlatStyle.Flat;
                button1.FlatAppearance.BorderSize = 0;
            }
            if (button2 != null)
            {
                button2.BackColor = secondaryBg;
                button2.FlatStyle = FlatStyle.Flat;
                button2.FlatAppearance.BorderSize = 0;
            }

            string iconPath = Path.Combine(Application.StartupPath, "Чудо обувь.ico");
            string logoPath = Path.Combine(Application.StartupPath, "Чудо обувь.png");

            if (File.Exists(iconPath)) { try { this.Icon = new Icon(iconPath); } catch { } }

            PictureBox logoPictureBox = new PictureBox();
            logoPictureBox.Size = new Size(150, 150);
            logoPictureBox.Location = new Point((this.ClientSize.Width - logoPictureBox.Width) / 2, 30);
            logoPictureBox.SizeMode = PictureBoxSizeMode.Zoom;

            if (File.Exists(logoPath))
            {
                try
                {
                    using (FileStream fs = new FileStream(logoPath, FileMode.Open, FileAccess.Read))
                        logoPictureBox.Image = Image.FromStream(fs);
                }
                catch { }
            }
            this.Controls.Add(logoPictureBox);

            Label lblTitle = new Label();
            lblTitle.Text = "Чудо обувь";
            lblTitle.Font = new Font("Calibri", 24F, FontStyle.Bold);
            lblTitle.ForeColor = accentColor;
            lblTitle.AutoSize = true;
            this.Controls.Add(lblTitle);
            lblTitle.Location = new Point((this.ClientSize.Width - lblTitle.Width) / 2, 190);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string login = textBox1 != null ? textBox1.Text.Trim() : "";
            if (string.IsNullOrEmpty(login)) return;

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT id_user, last_name, first_name, middle_name, id_role FROM [Users] WHERE login = @login";
                    SqlCommand command = new SqlCommand(query, connection);
                    command.Parameters.AddWithValue("@login", login);

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int userId = Convert.ToInt32(reader["id_user"]);
                            string lastName = reader["last_name"] != DBNull.Value ? reader["last_name"].ToString().Trim() : "";
                            string firstName = reader["first_name"] != DBNull.Value ? reader["first_name"].ToString().Trim() : "";
                            string middleName = reader["middle_name"] != DBNull.Value ? reader["middle_name"].ToString().Trim() : "";
                            string fullName = $"{lastName} {firstName} {middleName}".Trim();
                            string userRole = reader["id_role"].ToString().Trim();

                            var old = Application.OpenForms.OfType<Form2>().FirstOrDefault();
                            if (old != null) old.Close();

                            Form2 productsForm = new Form2(userId, fullName, userRole);
                            productsForm.Show();
                            this.Hide();
                        }
                        else
                        {
                            MessageBox.Show("Неверный логин", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            var old = Application.OpenForms.OfType<Form2>().FirstOrDefault();
            if (old != null) old.Close();

            Form2 productsForm = new Form2(-1, "Гость", "Гость");
            productsForm.Show();
            this.Hide();
        }
    }
}