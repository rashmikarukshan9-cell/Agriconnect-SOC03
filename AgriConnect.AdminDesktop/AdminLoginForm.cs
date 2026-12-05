using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AgriConnect.AdminDesktop
{
    public partial class AdminLoginForm : Form
    {
        private static readonly HttpClient httpClient = new HttpClient();

        private string AdminApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["AdminApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url)
                    ? "http://localhost:59880/"
                    : (url.EndsWith("/") ? url : url + "/");
            }
        }

        private string AdminLoginPath
        {
            get
            {
                string path = ConfigurationManager.AppSettings["AdminLoginPath"];
                return string.IsNullOrWhiteSpace(path)
                    ? "api/admin/login"
                    : path.TrimStart('/');
            }
        }

        public AdminLoginForm()
        {
            InitializeComponent();
            ApplyAttractiveLoginStyle();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            this.WindowState = FormWindowState.Normal;
            this.Size = new Size(700, 470);
            this.CenterToScreen();
        }

        private void ApplyAttractiveLoginStyle()
        {
            this.WindowState = FormWindowState.Normal;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(244, 247, 242);
            this.MinimumSize = new Size(600, 460);
            this.Size = new Size(700, 470);

            if (pnlHeader != null)
            {
                pnlHeader.BackColor = Color.FromArgb(27, 54, 32);
                pnlHeader.Height = 91;
            }

            if (lblHeaderTitle != null)
            {
                lblHeaderTitle.ForeColor = Color.White;
                lblHeaderTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            }

            if (lblUsername != null)
            {
                lblUsername.Text = "Admin Username:";
                lblUsername.ForeColor = Color.FromArgb(27, 54, 32);
                lblUsername.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            }

            if (lblPassword != null)
            {
                lblPassword.ForeColor = Color.FromArgb(27, 54, 32);
                lblPassword.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            }

            if (btnLogin != null)
            {
                btnLogin.BackColor = Color.FromArgb(44, 88, 50);
                btnLogin.ForeColor = Color.White;
                btnLogin.FlatStyle = FlatStyle.Flat;
                btnLogin.FlatAppearance.BorderSize = 0;
                btnLogin.Cursor = Cursors.Hand;
                btnLogin.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            }
        }

        private void SetLoginStatus(string message, bool isError)
        {
            lblLoginStatus.ForeColor = isError
                ? Color.FromArgb(180, 50, 41)
                : Color.FromArgb(44, 88, 50);
            lblLoginStatus.Text = message;
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                SetLoginStatus("Please enter both Admin Username and Password.", true);
                return;
            }

            btnLogin.Enabled = false;
            SetLoginStatus("Signing in...", false);

            try
            {
                string endpoint = AdminApiBaseUrl + AdminLoginPath;
                var payload = new
                {
                    Username = username,
                    Password = password
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(endpoint, content);
                    string respBody = await response.Content.ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {
                        string errorMessage = respBody;
                        try
                        {
                            JObject errObj = JObject.Parse(respBody);
                            string parsedMsg = errObj["message"]?.ToString()
                                ?? errObj["Message"]?.ToString();
                            if (!string.IsNullOrWhiteSpace(parsedMsg))
                            {
                                errorMessage = parsedMsg;
                            }
                        }
                        catch { }

                        SetLoginStatus(errorMessage, true);
                        return;
                    }

                    JObject obj = JObject.Parse(respBody);
                    string token = obj["token"]?.ToString()
                        ?? obj["Token"]?.ToString()
                        ?? obj["data"]?["token"]?.ToString()
                        ?? obj["data"]?["Token"]?.ToString()
                        ?? string.Empty;

                    if (string.IsNullOrWhiteSpace(token))
                    {
                        SetLoginStatus("Login response did not contain a token.", true);
                        return;
                    }

                    this.Hide();
                    using (var dashboard = new AdminDashboard(token))
                    {
                        dashboard.ShowDialog();
                    }
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                SetLoginStatus("Error: " + ex.Message, true);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    btnLogin.Enabled = true;
                }
            }
        }
    }
}