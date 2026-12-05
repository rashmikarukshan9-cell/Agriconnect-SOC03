using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Collections.Generic;
using System.Linq;

namespace AgriConnect.WebForms
{
    public partial class FarmerDashboard : Page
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
                return string.IsNullOrWhiteSpace(url)
                    ? "https://localhost:56445/"
                    : (url.EndsWith("/") ? url : url + "/");
            }
        }
        private string OfficerApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["OfficerApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url)
                    ? "http://localhost:55101/"
                    : (url.EndsWith("/") ? url : url + "/");
            }
        }

        private string CurrentFarmerId =>
            (Session["FarmerID"] ?? Session["UserId"])?.ToString()?.Trim() ?? string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            string role = Session["UserRole"]?.ToString()?.Trim() ?? string.Empty;
            if (!role.Equals("Farmer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(CurrentFarmerId))
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                lblFarmerId.Text = CurrentFarmerId;
                lblFarmerName.Text = Session["UserName"]?.ToString() ?? "Farmer";
                RegisterAsyncTask(new PageAsyncTask(LoadDashboardAsync));
            }
        }

        protected void btnRefreshAll_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(LoadDashboardAsync));
        }

        protected void gvQuotations_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            string status = DataBinder.Eval(e.Row.DataItem, "Status")?.ToString() ?? string.Empty;
            bool canAct = status.Equals("Approved by Officer", StringComparison.OrdinalIgnoreCase);

            Button btnConfirm = e.Row.FindControl("btnConfirm") as Button;
            Button btnDecline = e.Row.FindControl("btnDecline") as Button;

            if (btnConfirm != null) btnConfirm.Enabled = canAct;
            if (btnDecline != null) btnDecline.Enabled = canAct;
        }

        protected void gvQuotations_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "ConfirmQuotation" && e.CommandName != "DeclineQuotation") return;

            string quotationId = e.CommandArgument?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(quotationId)) return;

            RegisterAsyncTask(new PageAsyncTask(() => ProcessQuotationDecisionAsync(e.CommandName, quotationId)));
        }

        private async Task ProcessQuotationDecisionAsync(string commandName, string quotationId)
        {
            try
            {
                string route = commandName == "ConfirmQuotation"
                    ? $"api/farmer/confirm-quotation/{quotationId}/{CurrentFarmerId}"
                    : $"api/farmer/decline-quotation/{quotationId}/{CurrentFarmerId}";

                using (var content = new StringContent("{}", Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PutAsync(FarmerApiBaseUrl + route, content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject json = JObject.Parse(body);
                    bool ok = json["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    string msg = json["message"]?.ToString()
                        ?? (commandName == "ConfirmQuotation" ? "Quotation confirmed." : "Quotation declined.");

                    SetMessage(msg, !ok);
                }

                await LoadQuotationsAsync();
            }
            catch (Exception ex)
            {
                SetMessage("Error updating quotation: " + ex.Message, true);
            }
        }

        protected void btnSubmitRequest_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(SubmitSupplyRequestAsync));
        }

        private async Task SubmitSupplyRequestAsync()
        {
            string itemName = txtItemName.Text.Trim();
            if (string.IsNullOrWhiteSpace(itemName))
            {
                SetMessage("Please enter an Item Name for the supply request.", true);
                return;
            }

            int.TryParse(txtRequestedQty.Text.Trim(), out int qty);

          
            string unit = ddlUnit != null ? ddlUnit.SelectedValue : "Kg";
            string itemWithUnit = $"{itemName} ({unit})";

            string supplierId = string.IsNullOrWhiteSpace(txtSupplierId.Text) ? null : txtSupplierId.Text.Trim();
            string location = string.IsNullOrWhiteSpace(txtDeliveryLocation.Text) ? null : txtDeliveryLocation.Text.Trim();
            string prefDate = string.IsNullOrWhiteSpace(txtPreferredDate.Text) ? null : txtPreferredDate.Text.Trim();

            try
            {
                var payload = new
                {
                    ItemName = itemWithUnit,
                    RequestedQty = qty,
                    SupplierID = supplierId,
                    DeliveryLocation = location,
                    PreferredDate = prefDate
                };

                string json = JsonConvert.SerializeObject(payload);
                string url = $"{FarmerApiBaseUrl}api/farmer/supply-request/{CurrentFarmerId}";

                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(url, content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Supply request submitted.", !ok);

                    if (ok)
                    {
                        txtItemName.Text = string.Empty;
                        txtRequestedQty.Text = string.Empty;
                        if (ddlUnit != null && ddlUnit.Items.Count > 0) ddlUnit.SelectedIndex = 0;
                        txtSupplierId.Text = string.Empty;
                        txtDeliveryLocation.Text = string.Empty;
                        txtPreferredDate.Text = string.Empty;
                        lblRequestStatus.Text = "Submitted";
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error submitting supply request: " + ex.Message, true);
            }
        }

        protected void btnAddCrop_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(AddCropListingAsync));
        }

        private async Task AddCropListingAsync()
        {
            string cropName = txtCropName.Text.Trim();
            if (string.IsNullOrWhiteSpace(cropName))
            {
                SetMessage("Please enter a Crop Name.", true);
                return;
            }

            int.TryParse(txtCropQty.Text.Trim(), out int qty);
            decimal.TryParse(txtPricePerUnit.Text.Trim(), out decimal price);

            string photoPath = "Images/default-crop.jpg";

            if (fuCropPhoto.HasFile)
            {
                string ext = Path.GetExtension(fuCropPhoto.FileName)?.ToLowerInvariant() ?? string.Empty;
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".webp")
                {
                    SetMessage("Please upload a valid image file (.jpg, .jpeg, .png, or .webp).", true);
                    return;
                }

                string folderVirtual = "~/Images/Crops/";
                string folderPhysical = Server.MapPath(folderVirtual);
                if (!Directory.Exists(folderPhysical))
                {
                    Directory.CreateDirectory(folderPhysical);
                }

                string fileName = $"crop_{Guid.NewGuid():N}{ext}";
                string fullPhysicalPath = Path.Combine(folderPhysical, fileName);
                fuCropPhoto.SaveAs(fullPhysicalPath);

                photoPath = "Images/Crops/" + fileName;
            }

            try
            {
                string cropUnit = ddlCropUnit != null ? ddlCropUnit.SelectedValue : "Kg";
                var payload = new
                {
                    FarmerID = CurrentFarmerId,
                    CropName = cropName,
                    Quantity = qty,
                    Unit = cropUnit,
                    PricePerUnit = price,
                    PhotoPath = photoPath
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(FarmerApiBaseUrl + "api/farmer/marketplace/add", content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Crop listing added.", !ok);

                    if (ok)
                    {
                        txtCropName.Text = string.Empty;
                        txtCropQty.Text = string.Empty;
                        if (ddlCropUnit != null && ddlCropUnit.Items.Count > 0) ddlCropUnit.SelectedIndex = 0;
                        txtPricePerUnit.Text = string.Empty;
                        await LoadMarketplaceAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error adding crop listing: " + ex.Message, true);
            }
        }

        protected void btnLogout_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect("~/Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected string ResolveCropImage(object rawPath)
        {
            string p = rawPath?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(p)) return ResolveUrl("~/Images/default-crop.jpg");
            if (p.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return p;
            if (p.StartsWith("~/")) return ResolveUrl(p);
            return ResolveUrl("~/" + p.TrimStart('/'));
        }
        protected string GetDeliveryBadgeClass(object statusObj)
        {
            string s = (statusObj?.ToString() ?? "").Trim();
            if (s.Equals("Delivered", StringComparison.OrdinalIgnoreCase))
                return "del-badge del-delivered";
            if (s.Equals("Dispatched", StringComparison.OrdinalIgnoreCase) || s.Equals("In Transit", StringComparison.OrdinalIgnoreCase))
                return "del-badge del-dispatched";
            if (s.Equals("Order Confirmed", StringComparison.OrdinalIgnoreCase))
                return "del-badge del-confirmed";
            return "del-badge del-pending";
        }

        private async Task LoadDashboardAsync()
        {
            await LoadQuotationsAsync();
            await LoadMarketplaceAsync();
            await LoadFarmerRecommendationsAsync();
        }

        private async Task LoadQuotationsAsync()
        {
            try
            {
                var deliveryStatusByReqId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    HttpResponseMessage reqResp = await httpClient.GetAsync($"{FarmerApiBaseUrl}api/farmer/requests/{CurrentFarmerId}");
                    if (reqResp.IsSuccessStatusCode)
                    {
                        string reqBody = await reqResp.Content.ReadAsStringAsync();
                        JArray reqArr = JArray.Parse(reqBody);
                        foreach (JToken reqToken in reqArr)
                        {
                            string reqId = reqToken["RequestID"]?.ToString()?.Trim();
                            string reqStatus = reqToken["Status"]?.ToString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(reqId))
                            {
                                deliveryStatusByReqId[reqId] = string.IsNullOrWhiteSpace(reqStatus)
                                    ? "Pending Confirmation"
                                    : reqStatus;
                            }
                        }
                    }
                }
                catch
                {
                    // Requests endpoint fail වුණත් quotations load වෙන්න ඉඩ දෙන්න
                }
                string url = $"{FarmerApiBaseUrl}api/farmer/quotations/{CurrentFarmerId}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    SetMessage($"Failed to load quotations (HTTP {(int)response.StatusCode}).", true);
                    return;
                }

                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("QuotationID", typeof(string));
                dt.Columns.Add("SupplierID", typeof(string));
                dt.Columns.Add("RequestID", typeof(string));
                dt.Columns.Add("ProposedPrice", typeof(decimal));
                dt.Columns.Add("StockQuantity", typeof(int));
                dt.Columns.Add("DeliveryEstimate", typeof(string));
                dt.Columns.Add("Status", typeof(string));
                dt.Columns.Add("DeliveryStatus", typeof(string));

                foreach (JToken t in arr)
                {
                    string reqId = t["RequestID"]?.ToString() ?? "";
                    string delStatus = deliveryStatusByReqId.TryGetValue(reqId, out string mappedStatus) && !string.IsNullOrWhiteSpace(mappedStatus)
                        ? mappedStatus
                        : "Pending Confirmation";
                    DataRow r = dt.NewRow();
                    r["QuotationID"] = t["QuotationID"]?.ToString() ?? "";
                    r["SupplierID"] = t["SupplierID"]?.ToString() ?? "";
                    r["RequestID"] = t["RequestID"]?.ToString() ?? "";
                    r["ProposedPrice"] = t["ProposedPrice"]?.Value<decimal>() ?? 0m;
                    r["StockQuantity"] = t["StockQuantity"]?.Value<int>() ?? 0;
                    r["DeliveryEstimate"] = t["DeliveryEstimate"]?.ToString() ?? "";
                    r["Status"] = t["Status"]?.ToString() ?? "";
                    r["DeliveryStatus"] = delStatus;
                    dt.Rows.Add(r);
                }

                lblQuotationCount.Text = dt.Rows.Count.ToString();
                gvQuotations.DataSource = dt;
                gvQuotations.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading quotations: " + ex.Message, true);
            }
        }

        private async Task LoadMarketplaceAsync()
        {
            try
            {
                HttpResponseMessage response = await httpClient.GetAsync(FarmerApiBaseUrl + "api/farmer/marketplace");
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode) return;

                JArray arr = JArray.Parse(body);
                lblMarketplaceCount.Text = arr.Count.ToString();

                DataTable dt = new DataTable();
                dt.Columns.Add("CropName", typeof(string));
                dt.Columns.Add("Quantity", typeof(int));
                dt.Columns.Add("Unit", typeof(string));
                dt.Columns.Add("PricePerUnit", typeof(decimal));
                dt.Columns.Add("FarmerName", typeof(string));
                dt.Columns.Add("PhotoPath", typeof(string));

                foreach (JToken t in arr)
                {
                    DataRow r = dt.NewRow();
                    r["CropName"] = t["CropName"]?.ToString() ?? "";
                    r["Quantity"] = t["Quantity"]?.Value<int>() ?? 0;
                    r["Unit"] = t["Unit"]?.ToString() ?? "Kg";
                    r["PricePerUnit"] = t["PricePerUnit"]?.Value<decimal>() ?? 0m;
                    r["FarmerName"] = t["FarmerName"]?.ToString() ?? "";
                    r["PhotoPath"] = t["PhotoPath"]?.ToString() ?? "Images/default-crop.jpg";
                    dt.Rows.Add(r);
                }

                rptMarketplace.DataSource = dt;
                rptMarketplace.DataBind();
            }
            catch
            {
                // Ignore marketplace preview errors so main dashboard stays clean
            }
        }
        private async Task LoadFarmerRecommendationsAsync()
        {
            try
            {
                var farmerRequestIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var farmerQuotationIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (DataKey key in gvQuotations.DataKeys)
                {
                    string qId = key.Value?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(qId))
                    {
                        farmerQuotationIds.Add(qId);
                    }
                }

                foreach (GridViewRow row in gvQuotations.Rows)
                {
                    if (row.RowType == DataControlRowType.DataRow && row.Cells.Count > 2)
                    {
                        string reqId = System.Web.HttpUtility.HtmlDecode(row.Cells[2].Text)?.Trim();
                        if (!string.IsNullOrWhiteSpace(reqId) && reqId != "&nbsp;")
                        {
                            farmerRequestIds.Add(reqId);
                        }
                    }
                }

                HttpResponseMessage response = await httpClient.GetAsync(OfficerApiBaseUrl + "api/officer/recommendations");
                if (!response.IsSuccessStatusCode) return;

                string body = await response.Content.ReadAsStringAsync();
                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("LogId", typeof(string));
                dt.Columns.Add("OfficerId", typeof(string));
                dt.Columns.Add("Details", typeof(string));

                string farmerTag = $"[Farmer:{CurrentFarmerId}]";

                foreach (JToken t in arr)
                {
                    string details = t["Details"]?.ToString() ?? string.Empty;

                    bool isDirectFarmer = !string.IsNullOrWhiteSpace(CurrentFarmerId) &&
                                          details.IndexOf(farmerTag, StringComparison.OrdinalIgnoreCase) >= 0;

                    bool isGeneral = details.IndexOf("[General:", StringComparison.OrdinalIgnoreCase) >= 0;

                    bool isMatchingRequest = farmerRequestIds.Any(reqId =>
                        details.IndexOf($"[SupplyRequest:{reqId}]", StringComparison.OrdinalIgnoreCase) >= 0);

                    bool isMatchingQuotation = farmerQuotationIds.Any(qId =>
                        details.IndexOf($"[Quotation:{qId}]", StringComparison.OrdinalIgnoreCase) >= 0);

                    if (isDirectFarmer || isGeneral || isMatchingRequest || isMatchingQuotation)
                    {
                        DataRow r = dt.NewRow();
                        r["LogId"] = t["LogId"]?.ToString() ?? "";
                        r["OfficerId"] = t["OfficerId"]?.ToString() ?? "";
                        r["Details"] = details;
                        dt.Rows.Add(r);
                    }
                }

                gvFarmerRecommendations.DataSource = dt;
                gvFarmerRecommendations.DataBind();
            }
            catch
            {
                // Keep dashboard clean if officer service is temporarily unreachable
            }
        }

        private void SetMessage(string message, bool isError)
        {
            lblStatus.Visible = true;
            lblStatus.Text = message;
            lblStatus.ForeColor = isError ? Color.FromArgb(158, 36, 28) : Color.FromArgb(24, 92, 38);
            lblStatus.BackColor = isError ? Color.FromArgb(253, 236, 234) : Color.FromArgb(230, 246, 233);
        }
    }
}