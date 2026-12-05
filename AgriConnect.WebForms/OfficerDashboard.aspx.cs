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

namespace AgriConnect.WebForms
{
    public partial class OfficerDashboard : Page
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

        private string CurrentOfficerId =>
            (Session["OfficerID"] ?? Session["UserId"])?.ToString()?.Trim() ?? string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            string role = Session["UserRole"]?.ToString()?.Trim() ?? string.Empty;
            if (!role.Equals("Officer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(CurrentOfficerId))
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                lblOfficerId.Text = CurrentOfficerId;
                lblOfficerName.Text = Session["UserName"]?.ToString() ?? "Agricultural Officer";
                RegisterAsyncTask(new PageAsyncTask(LoadDashboardAsync));
            }
        }

        protected void btnRefreshAll_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(LoadDashboardAsync));
        }

        protected void gvQuotations_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            string arg = e.CommandArgument?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(arg)) return;

            if (e.CommandName == "AssignQuote")
            {
                RegisterAsyncTask(new PageAsyncTask(() => AssignTargetToMeAsync("Quotation", arg)));
            }
            else if (e.CommandName == "ApproveQuote")
            {
                RegisterAsyncTask(new PageAsyncTask(() => ProcessQuotationDecisionAsync(arg, true)));
            }
            else if (e.CommandName == "RejectQuote")
            {
                RegisterAsyncTask(new PageAsyncTask(() => ProcessQuotationDecisionAsync(arg, false)));
            }
            else if (e.CommandName == "ViewStock")
            {
                RegisterAsyncTask(new PageAsyncTask(() => LoadSupplierInventoryReadOnlyAsync(arg)));
            }
        }

        protected void gvRequests_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            string requestId = e.CommandArgument?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(requestId)) return;

            if (e.CommandName == "AssignRequest")
            {
                RegisterAsyncTask(new PageAsyncTask(() => AssignTargetToMeAsync("Request", requestId)));
            }
            else if (e.CommandName == "ApproveRequest")
            {
                RegisterAsyncTask(new PageAsyncTask(() => ApproveRequestAsync(requestId)));
            }
            else if (e.CommandName == "RejectRequest")
            {
                RegisterAsyncTask(new PageAsyncTask(() => RejectRequestAsync(requestId)));
            }
        }

        protected void btnAddReport_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(AddInspectionReportAsync));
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
            await LoadAssignedWorkAsync();
            await LoadReportsAsync();
            await LoadComplianceSummaryAsync();
            await LoadRecommendationsAsync();
            await LoadComplaintsAsync();
        }

        private async Task AssignTargetToMeAsync(string targetType, string targetId)
        {
            try
            {
                var payload = new
                {
                    OfficerID = CurrentOfficerId,
                    TargetType = targetType,
                    TargetId = targetId
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(OfficerApiBaseUrl + "api/officer/assign-target", content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? $"{targetType} assigned.", !ok);

                    if (ok)
                    {
                        await LoadAssignedWorkAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage($"Error assigning {targetType}: " + ex.Message, true);
            }
        }

        private async Task LoadAssignedWorkAsync()
        {
            try
            {
                string url = $"{OfficerApiBaseUrl}api/officer/assigned/{Uri.EscapeDataString(CurrentOfficerId)}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    SetMessage($"Failed to load assigned items (HTTP {(int)response.StatusCode}).", true);
                    return;
                }

                JObject root = JObject.Parse(body);
                JArray reqArr = root["requests"] as JArray ?? new JArray();
                JArray qArr = root["quotations"] as JArray ?? new JArray();

                DataTable dtReq = new DataTable();
                dtReq.Columns.Add("RequestID", typeof(string));
                dtReq.Columns.Add("FarmerID", typeof(string));
                dtReq.Columns.Add("ItemName", typeof(string));
                dtReq.Columns.Add("Quantity", typeof(int));
                dtReq.Columns.Add("AssignedOfficerID", typeof(string));
                dtReq.Columns.Add("Status", typeof(string));

                foreach (JToken t in reqArr)
                {
                    DataRow r = dtReq.NewRow();
                    r["RequestID"] = t["RequestID"]?.ToString() ?? "";
                    r["FarmerID"] = t["FarmerID"]?.ToString() ?? "";
                    r["ItemName"] = t["ItemName"]?.ToString() ?? "";
                    r["Quantity"] = t["Quantity"]?.Value<int>() ?? 0;
                    r["AssignedOfficerID"] = t["AssignedOfficerID"]?.ToString() ?? "Unassigned";
                    r["Status"] = t["Status"]?.ToString() ?? "";
                    dtReq.Rows.Add(r);
                }

                lblPendingReqCount.Text = dtReq.Rows.Count.ToString();
                gvRequests.DataSource = dtReq;
                gvRequests.DataBind();

                DataTable dtQuote = new DataTable();
                dtQuote.Columns.Add("QuotationID", typeof(string));
                dtQuote.Columns.Add("SupplierID", typeof(string));
                dtQuote.Columns.Add("RequestID", typeof(string));
                dtQuote.Columns.Add("ProposedPrice", typeof(decimal));
                dtQuote.Columns.Add("AssignedOfficerID", typeof(string));
                dtQuote.Columns.Add("Status", typeof(string));

                foreach (JToken t in qArr)
                {
                    DataRow r = dtQuote.NewRow();
                    r["QuotationID"] = t["QuotationID"]?.ToString() ?? "";
                    r["SupplierID"] = t["SupplierID"]?.ToString() ?? "";
                    r["RequestID"] = t["RequestID"]?.ToString() ?? "";
                    r["ProposedPrice"] = t["ProposedPrice"]?.Value<decimal>() ?? 0m;
                    r["AssignedOfficerID"] = t["AssignedOfficerID"]?.ToString() ?? "Unassigned";
                    r["Status"] = t["Status"]?.ToString() ?? "";
                    dtQuote.Rows.Add(r);
                }

                lblPendingQuoteCount.Text = dtQuote.Rows.Count.ToString();
                gvQuotations.DataSource = dtQuote;
                gvQuotations.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading assigned work: " + ex.Message, true);
            }
        }

        private async Task TryRecordInlineComplianceAsync(string targetRequestId, string defaultNote)
        {
            string compReqId = txtComplianceRequestId.Text.Trim();
            string reqIdToUse = !string.IsNullOrWhiteSpace(compReqId) ? compReqId : targetRequestId;
            if (string.IsNullOrWhiteSpace(reqIdToUse)) return;

            string compStatus = ddlComplianceStatus.SelectedValue;
            string notes = string.IsNullOrWhiteSpace(txtSuitabilityNotes.Text) ? defaultNote : txtSuitabilityNotes.Text.Trim();

            var payload = new
            {
                OfficerID = CurrentOfficerId,
                RequestID = reqIdToUse,
                ComplianceStatus = compStatus,
                SuitabilityNotes = notes
            };

            string json = JsonConvert.SerializeObject(payload);
            using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
            {
                HttpResponseMessage compResp = await httpClient.PostAsync(OfficerApiBaseUrl + "api/officer/compliance/check", content);
                if (!compResp.IsSuccessStatusCode)
                {
                    SetMessage($"Warning: Compliance log could not be saved (HTTP {(int)compResp.StatusCode}).", true);
                }
            }
        }

        private async Task ProcessQuotationDecisionAsync(string quotationId, bool isApprove)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(txtComplianceRequestId.Text.Trim()))
                {
                    await TryRecordInlineComplianceAsync(string.Empty, $"Quotation {quotationId} reviewed");
                }

                string actionPath = isApprove ? "approve-quotation" : "reject-quotation";
                string url = $"{OfficerApiBaseUrl}api/officer/{actionPath}/{Uri.EscapeDataString(quotationId)}/{Uri.EscapeDataString(CurrentOfficerId)}";

                using (var content = new StringContent("{}", Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PutAsync(url, content);
                    string body = await response.Content.ReadAsStringAsync();

                    if (string.IsNullOrWhiteSpace(body) || body.TrimStart().StartsWith("<"))
                    {
                        SetMessage($"Quotation endpoint returned invalid/HTML response (HTTP {(int)response.StatusCode}).", true);
                        return;
                    }

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Quotation updated.", !ok);

                    if (ok)
                    {
                        await LoadAssignedWorkAsync();
                        await LoadComplianceSummaryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error updating quotation: " + ex.Message, true);
            }
        }

        private async Task ApproveRequestAsync(string requestId)
        {
            try
            {
                if (string.Equals(ddlComplianceStatus.SelectedValue, "Non-Compliant", StringComparison.OrdinalIgnoreCase))
                {
                    SetMessage($"Request {requestId} is marked Non-Compliant and cannot be approved.", true);
                    return;
                }

                await TryRecordInlineComplianceAsync(requestId, $"Request {requestId} verified and approved");
                string url = $"{OfficerApiBaseUrl}api/officer/approve-request/{Uri.EscapeDataString(requestId)}/{Uri.EscapeDataString(CurrentOfficerId)}";
                using (var content = new StringContent("{}", Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PutAsync(url, content);
                    string body = await response.Content.ReadAsStringAsync();

                    if (string.IsNullOrWhiteSpace(body) || body.TrimStart().StartsWith("<"))
                    {
                        SetMessage($"Approve endpoint returned invalid/HTML response (HTTP {(int)response.StatusCode}).", true);
                        return;
                    }

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Request approved.", !ok);

                    if (ok)
                    {
                        await LoadAssignedWorkAsync();
                        await LoadComplianceSummaryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error approving request: " + ex.Message, true);
            }
        }

        private async Task RejectRequestAsync(string requestId)
        {
            try
            {
                await TryRecordInlineComplianceAsync(requestId, $"Request {requestId} reviewed and rejected");
                string url = $"{OfficerApiBaseUrl}api/officer/reject-request/{Uri.EscapeDataString(requestId)}/{Uri.EscapeDataString(CurrentOfficerId)}";
                using (var content = new StringContent("{}", Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PutAsync(url, content);
                    string body = await response.Content.ReadAsStringAsync();

                    if (string.IsNullOrWhiteSpace(body) || body.TrimStart().StartsWith("<"))
                    {
                        SetMessage($"Reject endpoint returned HTML/empty response (HTTP {(int)response.StatusCode}). Check Officer API & route.", true);
                        return;
                    }

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Request rejected.", !ok);

                    if (ok)
                    {
                        await LoadAssignedWorkAsync();
                        await LoadComplianceSummaryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error rejecting request: " + ex.Message, true);
            }
        }

        private async Task LoadSupplierInventoryReadOnlyAsync(string supplierId)
        {
            try
            {
                string url = $"{SupplierApiBaseUrl}api/supplier/inventory/{Uri.EscapeDataString(supplierId)}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    SetMessage($"Failed to load inventory for Supplier {supplierId} (HTTP {(int)response.StatusCode}).", true);
                    return;
                }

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

                lblSelectedSupplierStock.Text = $"Supplier {supplierId} ({dt.Rows.Count} items)";
                gvSupplierInventory.DataSource = dt;
                gvSupplierInventory.DataBind();
                SetMessage($"Loaded read-only inventory for Supplier {supplierId}.", false);
            }
            catch (Exception ex)
            {
                SetMessage("Error loading supplier inventory: " + ex.Message, true);
            }
        }

        private async Task AddInspectionReportAsync()
        {
            string title = txtReportTitle.Text.Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                SetMessage("Please enter an inspection report title.", true);
                return;
            }

            string status = ddlReportStatus.SelectedValue;

            try
            {
                var payload = new
                {
                    Title = title,
                    Status = status
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(OfficerApiBaseUrl + "api/officer/add-report", content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Report submitted.", !ok);

                    if (ok)
                    {
                        txtReportTitle.Text = string.Empty;
                        await LoadReportsAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error submitting inspection report: " + ex.Message, true);
            }
        }

        private async Task LoadReportsAsync()
        {
            try
            {
                HttpResponseMessage response = await httpClient.GetAsync(OfficerApiBaseUrl + "api/officer/reports");
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode) return;

                JArray arr = JArray.Parse(body);

                DataTable dt = new DataTable();
                dt.Columns.Add("ReportID", typeof(string));
                dt.Columns.Add("Title", typeof(string));
                dt.Columns.Add("Status", typeof(string));
                dt.Columns.Add("Date", typeof(string));

                foreach (JToken t in arr)
                {
                    DataRow r = dt.NewRow();
                    r["ReportID"] = t["ReportID"]?.ToString() ?? "";
                    r["Title"] = t["Title"]?.ToString() ?? "";
                    r["Status"] = t["Status"]?.ToString() ?? "";
                    r["Date"] = t["Date"]?.ToString() ?? "";
                    dt.Rows.Add(r);
                }

                lblReportCount.Text = dt.Rows.Count.ToString();
                gvReports.DataSource = dt;
                gvReports.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading reports: " + ex.Message, true);
            }
        }

        protected void btnSubmitCompliance_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(SubmitComplianceCheckAsync));
        }

        protected void btnAddRecommendation_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(AddRecommendationAsync));
        }

        private async Task SubmitComplianceCheckAsync()
        {
            string requestId = txtComplianceRequestId.Text.Trim();
            string status = ddlComplianceStatus.SelectedValue;
            string notes = txtSuitabilityNotes.Text.Trim();

            if (string.IsNullOrWhiteSpace(requestId))
            {
                SetMessage("Please enter a Request ID for compliance check.", true);
                return;
            }

            try
            {
                var payload = new
                {
                    OfficerID = CurrentOfficerId,
                    RequestID = requestId,
                    ComplianceStatus = status,
                    SuitabilityNotes = notes
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(OfficerApiBaseUrl + "api/officer/compliance/check", content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Compliance check recorded.", !ok);

                    if (ok)
                    {
                        txtComplianceRequestId.Text = string.Empty;
                        txtSuitabilityNotes.Text = string.Empty;
                        await LoadComplianceSummaryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error recording compliance check: " + ex.Message, true);
            }
        }

        private async Task LoadComplianceSummaryAsync()
        {
            try
            {
                HttpResponseMessage response = await httpClient.GetAsync(OfficerApiBaseUrl + "api/officer/compliance-status");
                if (!response.IsSuccessStatusCode) return;

                string body = await response.Content.ReadAsStringAsync();
                JObject root = JObject.Parse(body);
                JToken mon = root["monitoring"];

                if (mon != null)
                {
                    lblComplianceChecksCount.Text = mon["RecordedComplianceChecks"]?.ToString() ?? "0";
                    lblCompPendingReq.Text = mon["PendingSupplyRequests"]?.ToString() ?? "0";
                    lblCompPendingQuote.Text = mon["PendingQuotationsForApproval"]?.ToString() ?? "0";
                    lblCompTotalReports.Text = mon["TotalInspectionReports"]?.ToString() ?? "0";
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error loading compliance summary: " + ex.Message, true);
            }
        }

        private async Task AddRecommendationAsync()
        {
            string targetType = ddlTargetType.SelectedValue;
            string targetId = txtTargetId.Text.Trim();
            string recText = txtRecommendationText.Text.Trim();

            if (string.IsNullOrWhiteSpace(recText))
            {
                SetMessage("Please enter a recommendation.", true);
                return;
            }

            try
            {
                var payload = new
                {
                    OfficerID = CurrentOfficerId,
                    TargetType = targetType,
                    TargetId = targetId,
                    RecommendationText = recText
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage response = await httpClient.PostAsync(OfficerApiBaseUrl + "api/officer/recommendations", content);
                    string body = await response.Content.ReadAsStringAsync();

                    JObject res = JObject.Parse(body);
                    bool ok = res["success"]?.Value<bool>() ?? response.IsSuccessStatusCode;
                    SetMessage(res["message"]?.ToString() ?? "Recommendation submitted.", !ok);

                    if (ok)
                    {
                        txtTargetId.Text = string.Empty;
                        txtRecommendationText.Text = string.Empty;
                        await LoadRecommendationsAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                SetMessage("Error submitting recommendation: " + ex.Message, true);
            }
        }

        private async Task LoadRecommendationsAsync()
        {
            try
            {
                HttpResponseMessage response = await httpClient.GetAsync(OfficerApiBaseUrl + "api/officer/recommendations");
                if (!response.IsSuccessStatusCode) return;

                string body = await response.Content.ReadAsStringAsync();
                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("LogId", typeof(string));
                dt.Columns.Add("OfficerId", typeof(string));
                dt.Columns.Add("Details", typeof(string));

                foreach (JToken t in arr)
                {
                    DataRow r = dt.NewRow();
                    r["LogId"] = t["LogId"]?.ToString() ?? "";
                    r["OfficerId"] = t["OfficerId"]?.ToString() ?? "";
                    r["Details"] = t["Details"]?.ToString() ?? "";
                    dt.Rows.Add(r);
                }

                gvRecommendations.DataSource = dt;
                gvRecommendations.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading recommendations: " + ex.Message, true);
            }
        }

        private void SetMessage(string message, bool isError)
        {
            lblStatus.Visible = true;
            lblStatus.Text = message;
            lblStatus.ForeColor = isError ? Color.FromArgb(158, 36, 28) : Color.FromArgb(24, 92, 38);
            lblStatus.BackColor = isError ? Color.FromArgb(253, 236, 234) : Color.FromArgb(230, 246, 233);
        }
        protected void btnRefreshComplaints_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(LoadComplaintsAsync));
        }

        private async Task LoadComplaintsAsync()
        {
            try
            {
                HttpResponseMessage response = await httpClient.GetAsync(OfficerApiBaseUrl + "api/officer/complaints");
                string body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    SetMessage($"Failed to load complaints (HTTP {(int)response.StatusCode}).", true);
                    return;
                }

                JObject root = JObject.Parse(body);
                JArray arr = root["data"] as JArray ?? new JArray();

                DataTable dt = new DataTable();
                dt.Columns.Add("FeedbackID", typeof(string));
                dt.Columns.Add("UserName", typeof(string));
                dt.Columns.Add("UserRole", typeof(string));
                dt.Columns.Add("Rating", typeof(int));
                dt.Columns.Add("Comment", typeof(string));
                dt.Columns.Add("SubmittedAt", typeof(string));

                foreach (JToken t in arr)
                {
                    string comment = t["Comment"]?.ToString() ?? "";
                    if (!comment.TrimStart().StartsWith("[COMPLAINT]", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    DataRow r = dt.NewRow();
                    r["FeedbackID"] = t["FeedbackID"]?.ToString() ?? "";
                    r["UserName"] = t["UserName"]?.ToString() ?? "";
                    r["UserRole"] = t["UserRole"]?.ToString() ?? "";
                    r["Rating"] = t["Rating"]?.Value<int>() ?? 0;
                    r["Comment"] = comment;
                    r["SubmittedAt"] = t["SubmittedAt"]?.ToString() ?? "";
                    dt.Rows.Add(r);
                }
                gvComplaints.DataSource = dt;
                gvComplaints.DataBind();
            }
            catch (Exception ex)
            {
                SetMessage("Error loading complaints: " + ex.Message, true);
            }
        }
    }
}