using Newtonsoft.Json;
using System;
using System.Configuration;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI;

namespace AgriConnect.WebForms
{
    public partial class Register : Page
    {
        private static readonly HttpClient httpClient = new HttpClient();

        private string FarmerApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["FarmerApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url) ? "https://localhost:56445/" : (url.EndsWith("/") ? url : url + "/");
            }
        }

        private string SupplierApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["SupplierApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url) ? "http://localhost:59878/" : (url.EndsWith("/") ? url : url + "/");
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                UpdateRoleFields();
            }
        }

        protected void ddlRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            lblMessage.Text = string.Empty;
            UpdateRoleFields();
        }

        private void UpdateRoleFields()
        {
            string role = ddlRole.SelectedValue;
            pnlSupplierFields.Visible = (role == "Supplier");
            lblNameLabel.Text = (role == "Supplier") ? "Supplier Name" : "Full Name";
        }

        protected void btnRegister_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(RegisterUserAsync));
        }

        private async Task RegisterUserAsync()
        {
            lblMessage.Text = string.Empty;

            string role = ddlRole.SelectedValue;
            string name = txtFullName.Text.Trim();
            string companyName = txtCompanyName.Text.Trim();
            string location = txtLocation.Text.Trim();
            string email = txtEmail.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string category = txtCategory.Text.Trim();
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;
            string effectiveName = (role == "Supplier" && string.IsNullOrEmpty(name))
    ? companyName
    : name;

            if (string.IsNullOrEmpty(effectiveName) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                lblMessage.CssClass = "msg-error";
                lblMessage.Text = "Please fill in Name, Email, and Password.";
                return;
            }

            if (password != confirmPassword)
            {
                lblMessage.CssClass = "msg-error";
                lblMessage.Text = "Password and Confirm Password do not match.";
                return;
            }

            try
            {
                string endpoint;
                object payload;

                if (role == "Farmer")
                {
                    endpoint = FarmerApiBaseUrl + "api/farmer/register";
                    payload = new
                    {
                        FullName = name,
                        Email = email,
                        Password = password,
                        ContactNumber = phone,
                        Category = string.IsNullOrEmpty(category) ? "General" : category
                    };
                }
                else
                {
                    endpoint = SupplierApiBaseUrl + "api/supplier/register";
                    payload = new
                    {
                        SupplierName = effectiveName,
                        CompanyName = string.IsNullOrEmpty(companyName) ? effectiveName : companyName,
                        Phone = phone,
                        Password = password,
                        Email = email,
                        Location = location,
                        Category = string.IsNullOrEmpty(category) ? "General" : category
                    };
                }

                string json = JsonConvert.SerializeObject(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                HttpResponseMessage response = await httpClient.PostAsync(endpoint, content);
                string respBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    ClearForm();
                    lblMessage.CssClass = "msg-success";
                    lblMessage.Text = role + " registered successfully! You can now log in.";
                }
                else
                {
                    lblMessage.CssClass = "msg-error";
                    lblMessage.Text = "Registration failed (HTTP " + (int)response.StatusCode + "): " + respBody;
                }
            }
            catch (Exception ex)
            {
                lblMessage.CssClass = "msg-error";
                lblMessage.Text = "Error registering user: " + ex.Message;
            }
        }

        private void ClearForm()
        {
            txtFullName.Text = string.Empty;
            txtCompanyName.Text = string.Empty;
            txtLocation.Text = string.Empty;
            txtEmail.Text = string.Empty;
            txtPhone.Text = string.Empty;
            txtCategory.Text = string.Empty;
            txtPassword.Text = string.Empty;
            txtConfirmPassword.Text = string.Empty;
        }
    }
}