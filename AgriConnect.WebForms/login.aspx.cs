using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI;

namespace AgriConnect.WebForms
{
    public partial class Login : Page
    {
        private static readonly HttpClient httpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var handler = new HttpClientHandler();
            handler.ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true;
            return new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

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

        private string OfficerApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["OfficerApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url) ? "http://localhost:55101/" : (url.EndsWith("/") ? url : url + "/");
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Redirect loop වැළැක්වීමට Page_Load තුළ auto-redirect නොකරයි
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(LoginUserAsync));
        }

        private async Task LoginUserAsync()
        {
            lblMessage.Text = string.Empty;

            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                lblMessage.Text = "Please enter both Email Address and Password.";
                return;
            }

            try
            {
                var payload = new
                {
                    Email = email,
                    Password = password
                };
                string json = JsonConvert.SerializeObject(payload);

                var candidates = new[]
                {
                    new { FallbackRole = "Farmer", Endpoint = FarmerApiBaseUrl + "api/farmer/login" },
                    new { FallbackRole = "Supplier", Endpoint = SupplierApiBaseUrl + "api/supplier/login" },
                    new { FallbackRole = "Officer", Endpoint = OfficerApiBaseUrl + "api/officer/login" }
                };

                JObject matchedObj = null;
                string matchedFallbackRole = null;
                string lastError = "Invalid email or password.";

                foreach (var item in candidates)
                {
                    try
                    {
                        HttpResponseMessage response;
                        string respBody;

                        using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                        {
                            response = await httpClient.PostAsync(item.Endpoint, content);
                            respBody = await response.Content.ReadAsStringAsync();
                        }

                        if (!response.IsSuccessStatusCode)
                        {
                            string errMsg = ExtractMessage(respBody);
                            if (!string.IsNullOrWhiteSpace(errMsg))
                            {
                                lastError = errMsg;
                            }
                            continue;
                        }

                        JObject obj = JObject.Parse(respBody);
                        JToken dataToken = obj["data"];
                        bool success = obj["success"] == null || obj["success"].Type == JTokenType.Null || obj["success"].Value<bool>();

                        if (!success)
                        {
                            string failMsg = FirstNonEmpty(obj["message"]?.ToString(), dataToken?["message"]?.ToString());
                            if (!string.IsNullOrWhiteSpace(failMsg))
                            {
                                lastError = failMsg;
                            }
                            continue;
                        }

                        matchedObj = obj;
                        matchedFallbackRole = item.FallbackRole;
                        break;
                    }
                    catch (Exception ex)
                    {
                        lastError = ex.Message;
                    }
                }

                if (matchedObj == null)
                {
                    lblMessage.Text = lastError;
                    return;
                }

                JToken dataObj = matchedObj["data"];

                string resolvedRole = FirstNonEmpty(
                    matchedObj["role"]?.ToString(),
                    matchedObj["Role"]?.ToString(),
                    dataObj?["role"]?.ToString(),
                    dataObj?["Role"]?.ToString(),
                    matchedFallbackRole
                );

                string token = FirstNonEmpty(
                    matchedObj["token"]?.ToString(),
                    matchedObj["Token"]?.ToString(),
                    dataObj?["token"]?.ToString(),
                    string.Empty
                );

                Session["UserRole"] = resolvedRole;
                Session["UserEmail"] = email;
                Session["AuthToken"] = token;

                if (resolvedRole.Equals("Farmer", StringComparison.OrdinalIgnoreCase))
                {
                    string farmerId = FirstNonEmpty(
                        matchedObj["farmerId"]?.ToString(),
                        matchedObj["FarmerID"]?.ToString(),
                        matchedObj["userId"]?.ToString(),
                        matchedObj["id"]?.ToString(),
                        dataObj?["farmerId"]?.ToString(),
                        dataObj?["FarmerID"]?.ToString(),
                        dataObj?["userId"]?.ToString(),
                        dataObj?["id"]?.ToString(),
                        string.Empty
                    );

                    string farmerName = FirstNonEmpty(
                        matchedObj["farmerName"]?.ToString(),
                        matchedObj["fullName"]?.ToString(),
                        matchedObj["name"]?.ToString(),
                        dataObj?["farmerName"]?.ToString(),
                        dataObj?["fullName"]?.ToString(),
                        dataObj?["name"]?.ToString(),
                        email
                    );

                    Session["FarmerID"] = farmerId;
                    Session["UserId"] = farmerId;
                    Session["UserName"] = farmerName;

                    Response.Redirect("~/FarmerDashboard.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                else if (resolvedRole.Equals("Supplier", StringComparison.OrdinalIgnoreCase))
                {
                    string supplierId = FirstNonEmpty(
                        matchedObj["supplierId"]?.ToString(),
                        matchedObj["SupplierID"]?.ToString(),
                        matchedObj["userId"]?.ToString(),
                        matchedObj["id"]?.ToString(),
                        dataObj?["supplierId"]?.ToString(),
                        dataObj?["SupplierID"]?.ToString(),
                        dataObj?["userId"]?.ToString(),
                        dataObj?["id"]?.ToString(),
                        string.Empty
                    );

                    string supplierName = FirstNonEmpty(
                        matchedObj["supplierName"]?.ToString(),
                        matchedObj["companyName"]?.ToString(),
                        matchedObj["fullName"]?.ToString(),
                        matchedObj["name"]?.ToString(),
                        dataObj?["supplierName"]?.ToString(),
                        dataObj?["companyName"]?.ToString(),
                        dataObj?["fullName"]?.ToString(),
                        dataObj?["name"]?.ToString(),
                        email
                    );

                    Session["SupplierID"] = supplierId;
                    Session["UserId"] = supplierId;
                    Session["UserName"] = supplierName;

                    Response.Redirect("~/SupplierDashboard.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                else if (resolvedRole.Equals("Officer", StringComparison.OrdinalIgnoreCase))
                {
                    string officerId = FirstNonEmpty(
                        matchedObj["officerId"]?.ToString(),
                        matchedObj["OfficerID"]?.ToString(),
                        matchedObj["userId"]?.ToString(),
                        matchedObj["id"]?.ToString(),
                        dataObj?["officerId"]?.ToString(),
                        dataObj?["OfficerID"]?.ToString(),
                        dataObj?["userId"]?.ToString(),
                        dataObj?["id"]?.ToString(),
                        string.Empty
                    );

                    string officerName = FirstNonEmpty(
                        matchedObj["officerName"]?.ToString(),
                        matchedObj["fullName"]?.ToString(),
                        matchedObj["name"]?.ToString(),
                        dataObj?["officerName"]?.ToString(),
                        dataObj?["fullName"]?.ToString(),
                        dataObj?["name"]?.ToString(),
                        email
                    );

                    Session["OfficerID"] = officerId;
                    Session["UserId"] = officerId;
                    Session["UserName"] = officerName;

                    Response.Redirect("~/OfficerDashboard.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                else
                {
                    Response.Redirect("~/Default.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
            }
            catch (Exception ex)
            {
                lblMessage.Text = "Error logging in: " + ex.Message;
            }
        }

        private static string FirstNonEmpty(params string[] values)
        {
            if (values == null) return string.Empty;
            foreach (string val in values)
            {
                if (!string.IsNullOrWhiteSpace(val))
                {
                    return val.Trim();
                }
            }
            return string.Empty;
        }

        private static string ExtractMessage(string rawBody)
        {
            if (string.IsNullOrWhiteSpace(rawBody)) return string.Empty;
            try
            {
                JObject errObj = JObject.Parse(rawBody);
                return errObj["message"]?.ToString() ?? errObj["Message"]?.ToString() ?? rawBody;
            }
            catch
            {
                return rawBody;
            }
        }
    }
}