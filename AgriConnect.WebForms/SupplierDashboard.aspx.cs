using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Collections.Generic;
using System.Linq;

namespace AgriConnect.WebForms
{
    public partial class SupplierDashboard : Page
    {
        private static readonly HttpClient httpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            System.Net.ServicePointManager.ServerCertificateValidationCallback =
         (sender, cert, chain, sslPolicyErrors) => true;

            return new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        private string SupplierApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["SupplierApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url)
                    ? "http://localhost:58602/"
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

        private string CurrentSupplierId =>
            (Session["SupplierID"] ?? Session["UserId"])?.ToString()?.Trim() ?? string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            string role = Session["UserRole"]?.ToString()?.Trim() ?? string.Empty;
            if (!role.Equals("Supplier", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(CurrentSupplierId))
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                lblSupplierId.Text = CurrentSupplierId;
                lblSupplierName.Text = Session["UserName"]?.ToString() ?? "Supplier";
                RegisterAsyncTask(new PageAsyncTask(LoadDashboardAsync));
            }
        }

        protected void btnRefreshAll_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(LoadDashboardAsync));
        }

        protected void gvRequests_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectRequest") return;

            string requestId = e.CommandArgument?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(requestId)) return;

            if (!IsRequestApprovedByOfficer(requestId))
            {
                SetMessage($"Request ID {requestId} is not 'Approved by Officer'. Quotations can only be submitted for officer-approved requests.", true);
                return;
            }

            txtRequestId.Text = requestId;
            SetMessage($"Selected Request ID {requestId}. Enter your proposed price and submit quotation.", false);
        }

        protected void btnSubmitQuotation_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(SubmitQuotationAsync));
        }

        private async Task SubmitQuotationAsync()
        {
            string requestId = txtRequestId.Text.Trim();
            if (string.IsNullOrWhiteSpace(requestId))
            {
                SetMessage("Please enter or select a Request ID.", true);
                return;
            }

            if (!decimal.TryParse(txtProposedPrice.Text.Trim(), out decimal price) || price <= 0)
            {
                SetMessage("Please enter a valid proposed price greater than 0.", true);
                return;
            }

            int.TryParse(txtStockQuantity.Text.Trim(), out int stockQty);
            string deliveryEstimate = string.IsNullOrWhiteSpace(txtDeliveryEstimate.Text)
                ? null
                : txtDeliveryEstimate.Text.Trim();
            if (!IsRequestApprovedByOfficer(requestId))

            {
                SetMessage($"Quotations can only be submitted for requests with status 'Approved by Officer' (Request ID: {requestId}).", true);
                return;
            }

            try
            {
                var payload = new
                {
                    SupplierID = CurrentSupplierId,
                    RequestID = requestId,
                    ProposedPrice = price,
                    StockQuantity = stockQty,
                    DeliveryEstimate = deliveryEstimate
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(SupplierApiBaseUrl + "api/supplier/submit-quotation", content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Quotation submitted.", !ok);

                    if (ok)
                    {
                        txtRequestId.Text = string.Empty;
                        txtProposedPrice.Text = string.Empty;
                        txtStockQuantity.Text = string.Empty;
                        txtDeliveryEstimate.Text = string.Empty;
                        await LoadQuotationsAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error submitting quotation: " + ex.Message, true);
            }
        }

        protected void btnAddInventory_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(AddInventoryAsync));
        }

        private async Task AddInventoryAsync()
        {
            string itemName = txtInvItemName.Text.Trim();
            if (string.IsNullOrWhiteSpace(itemName))
            {
                SetMessage("Please enter an inventory item name.", true);
                return;
            }

            int.TryParse(txtInvQuantity.Text.Trim(), out int qty);
            string unit = ddlInvUnit != null ? ddlInvUnit.SelectedValue : "Kg";
            decimal.TryParse(txtInvPrice.Text.Trim(), out decimal price);

            try
            {
                var payload = new
                {
                    SupplierID = CurrentSupplierId,
                    ItemName = itemName,
                    Quantity = qty,
                    Unit = unit,
                    Price = price
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(SupplierApiBaseUrl + "api/supplier/inventory/add", content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Inventory item added.", !ok);

                    if (ok)
                    {
                        txtInvItemName.Text = string.Empty;
                        txtInvQuantity.Text = string.Empty;
                        if (ddlInvUnit != null && ddlInvUnit.Items.Count > 0) ddlInvUnit.SelectedIndex = 0;
                        txtInvPrice.Text = string.Empty;
                        await LoadInventoryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error adding inventory item: " + ex.Message, true);
            }
        }
        protected void gvInventory_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            string supplyId = e.CommandArgument?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(supplyId)) return;

            if (e.CommandName == "EditInventory")
            {
                LinkButtonOrButtonPopulate(supplyId, e.CommandSource as Control);
            }
            else if (e.CommandName == "DeleteInventory")
            {
                RegisterAsyncTask(new PageAsyncTask(() => DeleteInventoryAsync(supplyId)));
            }
        }

        private void LinkButtonOrButtonPopulate(string supplyId, Control commandSource)
        {
            GridViewRow row = commandSource?.NamingContainer as GridViewRow;
            if (row == null)
            {
                foreach (GridViewRow r in gvInventory.Rows)
                {
                    if (r.RowType == DataControlRowType.DataRow &&
                        string.Equals(gvInventory.DataKeys[r.RowIndex]?.Value?.ToString()?.Trim(), supplyId, StringComparison.OrdinalIgnoreCase))
                    {
                        row = r;
                        break;
                    }
                }
            }

            if (row == null) return;

            // Columns: 0=SupplyID, 1=ItemName, 2=Quantity, 3=Unit, 4=Price, 5=Actions
            string itemName = row.Cells.Count > 1 ? Server.HtmlDecode(row.Cells[1].Text).Trim() : "";
            string qtyText = row.Cells.Count > 2 ? Server.HtmlDecode(row.Cells[2].Text).Trim() : "0";
            string unitText = row.Cells.Count > 3 ? Server.HtmlDecode(row.Cells[3].Text).Trim() : "Kg";
            string priceText = row.Cells.Count > 4 ? Server.HtmlDecode(row.Cells[4].Text).Replace(",", "").Trim() : "0";

            hfEditingSupplyId.Value = supplyId;
            txtInvItemName.Text = itemName;
            txtInvQuantity.Text = qtyText;
            txtInvPrice.Text = priceText;

            if (ddlInvUnit != null)
            {
                ListItem match = ddlInvUnit.Items.FindByValue(unitText) ?? ddlInvUnit.Items.FindByText(unitText);
                if (match != null)
                {
                    ddlInvUnit.ClearSelection();
                    match.Selected = true;
                }
            }

            btnAddInventory.Visible = false;
            btnUpdateInventory.Visible = true;
            btnCancelEditInventory.Visible = true;

            SetMessage($"Editing inventory item {supplyId}. Update fields and click 'Update Inventory'.", false);
        }

        protected void btnUpdateInventory_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(UpdateInventoryAsync));
        }

        protected void btnCancelEditInventory_Click(object sender, EventArgs e)
        {
            ResetInventoryForm();
            SetMessage("Inventory edit cancelled.", false);
        }

        private void ResetInventoryForm()
        {
            hfEditingSupplyId.Value = string.Empty;
            txtInvItemName.Text = string.Empty;
            txtInvQuantity.Text = string.Empty;
            if (ddlInvUnit != null && ddlInvUnit.Items.Count > 0) ddlInvUnit.SelectedIndex = 0;
            txtInvPrice.Text = string.Empty;

            btnAddInventory.Visible = true;
            btnUpdateInventory.Visible = false;
            btnCancelEditInventory.Visible = false;
        }

        private async Task UpdateInventoryAsync()
        {
            string supplyId = hfEditingSupplyId.Value?.Trim();
            if (string.IsNullOrWhiteSpace(supplyId))
            {
                SetMessage("No inventory item selected for update.", true);
                return;
            }

            string itemName = txtInvItemName.Text.Trim();
            if (string.IsNullOrWhiteSpace(itemName))
            {
                SetMessage("Please enter an inventory item name.", true);
                return;
            }

            int.TryParse(txtInvQuantity.Text.Trim(), out int qty);
            string unit = ddlInvUnit != null ? ddlInvUnit.SelectedValue : "Kg";
            decimal.TryParse(txtInvPrice.Text.Trim(), out decimal price);

            try
            {
                var payload = new
                {
                    SupplyID = supplyId,
                    SupplierID = CurrentSupplierId,
                    ItemName = itemName,
                    Quantity = qty,
                    Unit = unit,
                    Price = price
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    string url = $"{SupplierApiBaseUrl}api/supplier/inventory/update/{Uri.EscapeDataString(supplyId)}";
                    HttpResponseMessage response = await httpClient.PutAsync(url, content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Inventory item updated.", !ok);

                    if (ok)
                    {
                        ResetInventoryForm();
                        await LoadInventoryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error updating inventory item: " + ex.Message, true);
            }
        }

        private async Task DeleteInventoryAsync(string supplyId)
        {
            try
            {
                string url = $"{SupplierApiBaseUrl}api/supplier/inventory/delete/{Uri.EscapeDataString(supplyId)}?supplierId={Uri.EscapeDataString(CurrentSupplierId)}";
                HttpResponseMessage response = await httpClient.DeleteAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                JObject res = JObject.Parse(body);
                bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                SetMessage(res["message"]?.ToString() ?? "Inventory item deleted.", !ok);

                if (ok)
                {
                    if (string.Equals(hfEditingSupplyId.Value?.Trim(), supplyId, StringComparison.OrdinalIgnoreCase))
                    {
                        ResetInventoryForm();
                    }
                    await LoadInventoryAsync();
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error deleting inventory item: " + ex.Message, true);
            }
        }

        protected void btnLogout_Click(object sender, EventArgs e)
        {
            Session.Clear();
            Session.Abandon();
            Response.Redirect("~/Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private async Task LoadDashboardAsync()
        {
            lblStatus.Visible = false;
            await LoadNotificationsAsync();
            await LoadRequestsAsync();
            await LoadQuotationsAsync();
            await LoadDeliveriesAsync();
            await LoadInventoryAsync();
            await LoadSupplierRecommendationsAsync();
        }
        private async Task LoadDeliveriesAsync()
        {
            try
            {
                string url = $"{SupplierApiBaseUrl}api/supplier/deliveries/{CurrentSupplierId}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    SetMessage($"Deliveries API failed (HTTP {(int)response.StatusCode}): {body}", true);
                    return;
                }


                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("RequestID", typeof(string));
                dt.Columns.Add("QuotationID", typeof(string));
                dt.Columns.Add("FarmerID", typeof(string));
                dt.Columns.Add("ItemName", typeof(string));
                dt.Columns.Add("Quantity", typeof(int));
                dt.Columns.Add("Location", typeof(string));
                dt.Columns.Add("PreferredDate", typeof(string));
                dt.Columns.Add("Status", typeof(string));

                foreach (JToken t in arr)
                {
                    DataRow r = dt.NewRow();
                    r["RequestID"] = t["RequestID"]?.ToString() ?? "";
                    r["QuotationID"] = t["QuotationID"]?.ToString() ?? "";
                    r["FarmerID"] = t["FarmerID"]?.ToString() ?? "";
                    r["ItemName"] = t["ItemName"]?.ToString() ?? "";
                    r["Quantity"] = t["Quantity"]?.Value<int>() ?? 0;
                    r["Location"] = t["Location"]?.ToString() ?? "";
                    r["PreferredDate"] = t["PreferredDate"]?.ToString() ?? "";
                    r["Status"] = t["Status"]?.ToString() ?? "";
                    dt.Rows.Add(r);
                }

                gvDeliveries.DataSource = dt;
                gvDeliveries.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading deliveries: " + ex.Message, true);
            }
        }

        protected void gvDeliveries_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            string requestId = e.CommandArgument?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(requestId)) return;

            string newStatus = null;
            if (e.CommandName == "SetDispatched")
                newStatus = "Dispatched";
            else if (e.CommandName == "SetDelivered")
                newStatus = "Delivered";

            if (newStatus != null)
            {
                RegisterAsyncTask(new PageAsyncTask(() => UpdateDeliveryStatusAsync(requestId, newStatus)));
            }
        }

        private async Task UpdateDeliveryStatusAsync(string requestId, string newStatus)
        {
            try
            {
                var payload = new { DeliveryStatus = newStatus };
                string json = JsonConvert.SerializeObject(payload);

                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    string url = $"{SupplierApiBaseUrl}api/supplier/delivery-status/{requestId}/{CurrentSupplierId}";
                    HttpResponseMessage response = await httpClient.PutAsync(url, content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Delivery status updated.", !ok);

                    if (ok)
                    {
                        await LoadDeliveriesAsync();
                        await LoadRequestsAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error updating delivery status: " + ex.Message, true);
            }
        }
        private async Task LoadNotificationsAsync()
        {
            try
            {
                string url = $"{SupplierApiBaseUrl}api/supplier/notifications/{CurrentSupplierId}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    lblNotificationCount.Text = "0 Alerts";
                    SetMessage($"Notifications API failed (HTTP {(int)response.StatusCode}): {body}", true);
                    return;
                }

                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("RequestID", typeof(string));
                dt.Columns.Add("ItemName", typeof(string));
                dt.Columns.Add("Quantity", typeof(int));
                dt.Columns.Add("Location", typeof(string));
                dt.Columns.Add("PreferredDate", typeof(string));
                dt.Columns.Add("NotifiedAt", typeof(string));
                dt.Columns.Add("Message", typeof(string));

                foreach (JToken t in arr)
                {
                    DataRow r = dt.NewRow();
                    r["RequestID"] = t["RequestID"]?.ToString() ?? "";
                    r["ItemName"] = t["ItemName"]?.ToString() ?? "";
                    r["Quantity"] = t["Quantity"]?.Value<int>() ?? 0;
                    r["Location"] = t["Location"]?.ToString() ?? "";
                    r["PreferredDate"] = t["PreferredDate"]?.ToString() ?? "";
                    r["NotifiedAt"] = t["NotifiedAt"]?.ToString() ?? "";
                    r["Message"] = t["Message"]?.ToString() ?? "";
                    dt.Rows.Add(r);
                }

                lblNotificationCount.Text = $"{dt.Rows.Count} Alert(s)";
                gvNotifications.DataSource = dt;
                gvNotifications.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading regional notifications: " + ex.Message, true);
            }
        }
        private static int ParseIntSafe(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null) return 0;
            return int.TryParse(token.ToString(), out int val) ? val : 0;
        }

        private static decimal ParseDecimalSafe(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null) return 0m;
            return decimal.TryParse(token.ToString(), out decimal val) ? val : 0m;
        }

        private async Task LoadRequestsAsync()
        {
            try
            {
                string url = $"{SupplierApiBaseUrl}api/supplier/requests/{CurrentSupplierId}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    SetMessage($"Failed to load supply requests (HTTP {(int)response.StatusCode}).", true);
                    return;
                }

                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("RequestID", typeof(string));
                dt.Columns.Add("FarmerID", typeof(string));
                dt.Columns.Add("ItemName", typeof(string));
                dt.Columns.Add("Quantity", typeof(int));
                dt.Columns.Add("Location", typeof(string));
                dt.Columns.Add("PreferredDate", typeof(string));
                dt.Columns.Add("Status", typeof(string));

                foreach (JToken t in arr)
                {
                    DataRow r = dt.NewRow();
                    r["RequestID"] = t["RequestID"]?.ToString() ?? "";
                    r["FarmerID"] = t["FarmerID"]?.ToString() ?? "";
                    r["ItemName"] = t["ItemName"]?.ToString() ?? "";
                    r["Quantity"] = t["Quantity"]?.Value<int>() ?? 0;
                    r["Location"] = t["Location"]?.ToString() ?? "";
                    r["PreferredDate"] = t["PreferredDate"]?.ToString() ?? "";
                    r["Status"] = t["Status"]?.ToString() ?? "";
                    dt.Rows.Add(r);
                }

                lblRequestCount.Text = dt.Rows.Count.ToString();
                gvRequests.DataSource = dt;
                gvRequests.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading supply requests: " + ex.Message, true);
            }
        }

        private async Task LoadQuotationsAsync()
        {
            try
            {
                string url = $"{SupplierApiBaseUrl}api/supplier/quotations/{CurrentSupplierId}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode) return;

                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("QuotationID", typeof(string));
                dt.Columns.Add("RequestID", typeof(string));
                dt.Columns.Add("ProposedPrice", typeof(decimal));
                dt.Columns.Add("StockQuantity", typeof(int));
                dt.Columns.Add("DeliveryEstimate", typeof(string));
                dt.Columns.Add("Status", typeof(string));

                foreach (JToken t in arr)
                {
                    DataRow r = dt.NewRow();
                    r["QuotationID"] = t["QuotationID"]?.ToString() ?? "";
                    r["RequestID"] = t["RequestID"]?.ToString() ?? "";
                    r["ProposedPrice"] = t["ProposedPrice"]?.Value<decimal>() ?? 0m;
                    r["StockQuantity"] = t["StockQuantity"]?.Value<int>() ?? 0;
                    r["DeliveryEstimate"] = t["DeliveryEstimate"]?.ToString() ?? "";
                    r["Status"] = t["Status"]?.ToString() ?? "";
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

        private async Task LoadInventoryAsync()
        {
            try
            {
                string url = $"{SupplierApiBaseUrl}api/supplier/inventory/{CurrentSupplierId}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode) return;

                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("SupplyID", typeof(string));
                dt.Columns.Add("ItemName", typeof(string));
                dt.Columns.Add("Quantity", typeof(int));
                dt.Columns.Add("Unit", typeof(string));
                dt.Columns.Add("Price", typeof(decimal));

                foreach (JToken t in arr)
                {
                    DataRow r = dt.NewRow();
                    r["SupplyID"] = t["SupplyID"]?.ToString() ?? "";
                    r["ItemName"] = t["ItemName"]?.ToString() ?? "";
                    r["Quantity"] = t["Quantity"]?.Value<int>() ?? 0;
                    r["Unit"] = t["Unit"]?.ToString() ?? "Kg";
                    r["Price"] = t["Price"]?.Value<decimal>() ?? 0m;
                    dt.Rows.Add(r);
                }

                lblInventoryCount.Text = dt.Rows.Count.ToString();
                gvInventory.DataSource = dt;
                gvInventory.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading inventory: " + ex.Message, true);
            }
        }
        private async Task LoadSupplierRecommendationsAsync()
        {
            try
            {
                var supplierQuotationIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (DataKey key in gvQuotations.DataKeys)
                {
                    string qId = key.Value?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(qId))
                    {
                        supplierQuotationIds.Add(qId);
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

                string supplierTag = $"[Supplier:{CurrentSupplierId}]";

                foreach (JToken t in arr)
                {
                    string details = t["Details"]?.ToString() ?? string.Empty;

                    bool isDirectSupplier = !string.IsNullOrWhiteSpace(CurrentSupplierId) &&
                                            details.IndexOf(supplierTag, StringComparison.OrdinalIgnoreCase) >= 0;

                    bool isGeneral = details.IndexOf("[General:", StringComparison.OrdinalIgnoreCase) >= 0;

                    bool isMatchingQuotation = supplierQuotationIds.Any(qId =>
                        details.IndexOf($"[Quotation:{qId}]", StringComparison.OrdinalIgnoreCase) >= 0);

                    if (isDirectSupplier || isMatchingQuotation || isGeneral)
                    {
                        DataRow r = dt.NewRow();
                        r["LogId"] = t["LogId"]?.ToString() ?? "";
                        r["OfficerId"] = t["OfficerId"]?.ToString() ?? "";
                        r["Details"] = details;
                        dt.Rows.Add(r);
                    }
                }

                gvSupplierRecommendations.DataSource = dt;
                gvSupplierRecommendations.DataBind();
            }
            catch
            {
                // Keep dashboard clean if officer service is temporarily unreachable
            }
        }
        private bool IsRequestApprovedByOfficer(string requestId)
        {
            if (string.IsNullOrWhiteSpace(requestId)) return false;

            foreach (GridViewRow row in gvRequests.Rows)
            {
                if (row.RowType != DataControlRowType.DataRow) continue;

                string rowReqId = gvRequests.DataKeys[row.RowIndex]?.Value?.ToString()?.Trim();
                if (string.Equals(rowReqId, requestId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    // Columns: 0=RequestID, 1=FarmerID, 2=ItemName, 3=Quantity, 4=Location, 5=PreferredDate, 6=Status
                    string status = row.Cells.Count > 6 ? row.Cells[6].Text?.Trim() : string.Empty;
                    return string.Equals(status, "Approved by Officer", StringComparison.OrdinalIgnoreCase);
                }
            }

            return false;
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