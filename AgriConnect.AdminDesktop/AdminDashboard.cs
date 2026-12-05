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
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClosedXML.Excel;
using System.IO;

namespace AgriConnect.AdminDesktop
{
    public partial class AdminDashboard : Form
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

        private string OfficerApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["OfficerApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url)
                    ? "http://localhost:59879/"
                    : (url.EndsWith("/") ? url : url + "/");
            }
        }

        public AdminDashboard(string bearerToken = "")
        {
            InitializeComponent();
            StyleDataGrids();
            if (!string.IsNullOrWhiteSpace(bearerToken))
            {
                txtAdminToken.Text = bearerToken;
            }
        }

        private void StyleDataGrids()
        {
            DataGridView[] grids = { dgvUsers, dgvLogs, dgvInventory, dgvTransactions };
            foreach (var grid in grids)
            {
                if (grid == null) continue;
                grid.BackgroundColor = Color.White;
                grid.BorderStyle = BorderStyle.FixedSingle;
                grid.GridColor = Color.FromArgb(224, 230, 222);
                grid.EnableHeadersVisualStyles = false;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(27, 54, 32);
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                grid.ColumnHeadersHeight = 32;
                grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
                grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(222, 236, 223);
                grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(27, 54, 32);
                grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 247);
                grid.RowTemplate.Height = 26;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
            }
        }

        private void SetStatus(string message, bool isError)
        {
            lblStatus.ForeColor = isError
                ? Color.FromArgb(180, 50, 41)
                : Color.FromArgb(44, 88, 50);
            lblStatus.Text = message;
        }

        private string GetTokenOrWarn()
        {
            string token = txtAdminToken.Text.Trim();
            if (string.IsNullOrEmpty(token))
            {
                SetStatus("Please paste the Admin JWT Token from Admin Login.", true);
                return null;
            }
            return token;
        }

        // 1. Register Officer (POST api/officer/register)
        private async void btnRegisterOfficer_Click(object sender, EventArgs e)
        {
            string token = GetTokenOrWarn();
            if (token == null) return;

            string fullName = txtFullName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                SetStatus("Please fill in Full Name, Email, and Password.", true);
                return;
            }

            if (password != confirmPassword)
            {
                SetStatus("Password and Confirm Password do not match.", true);
                return;
            }

            btnRegisterOfficer.Enabled = false;
            try
            {
                string endpoint = OfficerApiBaseUrl + "api/officer/register";
                var payload = new
                {
                    FullName = fullName,
                    Email = email,
                    Phone = phone,
                    Password = password
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var request = new HttpRequestMessage(HttpMethod.Post, endpoint))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await httpClient.SendAsync(request);
                    string respBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        string officerId = string.Empty;
                        try
                        {
                            JObject obj = JObject.Parse(respBody);
                            officerId = obj["data"]?["OfficerID"]?.ToString()
                                ?? obj["data"]?["officerID"]?.ToString()
                                ?? string.Empty;
                        }
                        catch { }

                        txtFullName.Clear();
                        txtEmail.Clear();
                        txtPhone.Clear();
                        txtPassword.Clear();
                        txtConfirmPassword.Clear();

                        SetStatus(string.IsNullOrEmpty(officerId)
                            ? "Officer registered successfully!"
                            : "Officer registered successfully! ID: " + officerId, false);
                    }
                    else
                    {
                        SetStatus($"Register failed (HTTP {(int)response.StatusCode}): {respBody}", true);
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, true);
            }
            finally
            {
                btnRegisterOfficer.Enabled = true;
            }
        }

        // 2. Refresh Stats & Users (GET api/admin/system-stats & GET api/admin/users)
        private async void btnLoadStatsUsers_Click(object sender, EventArgs e)
        {
            btnLoadStatsUsers.Enabled = false;
            try
            {
                string token = txtAdminToken.Text.Trim();
                bool analyticsLoaded = false;

                if (!string.IsNullOrEmpty(token))
                {
                    using (var statsReq = new HttpRequestMessage(HttpMethod.Get, AdminApiBaseUrl + "api/admin/analytics"))
                    {
                        statsReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                        HttpResponseMessage statsResp = await httpClient.SendAsync(statsReq);
                        if (statsResp.IsSuccessStatusCode)
                        {
                            string statsJson = await statsResp.Content.ReadAsStringAsync();
                            JObject obj = JObject.Parse(statsJson);
                            var d = obj["data"] ?? obj;

                            lblStatsSummary.Text =
                                $"Farmers: {d["TotalFarmers"] ?? d["totalFarmers"] ?? 0} | " +
                                $"Suppliers: {d["TotalSuppliers"] ?? d["totalSuppliers"] ?? 0} | " +
                                $"Officers: {d["TotalOfficers"] ?? d["totalOfficers"] ?? 0} | " +
                                $"Pending Req: {d["PendingRequests"] ?? d["pendingRequests"] ?? 0} | " +
                                $"Approved Req: {d["ApprovedRequests"] ?? d["approvedRequests"] ?? 0} | " +
                                $"Confirmed Orders: {d["ConfirmedOrders"] ?? d["confirmedOrders"] ?? 0} | " +
                                $"Quotations: {d["TotalQuotations"] ?? d["totalQuotations"] ?? 0} (Accepted: {d["AcceptedQuotations"] ?? d["acceptedQuotations"] ?? 0}) | " +
                                $"Inventory Items: {d["TotalInventoryItems"] ?? d["totalInventoryItems"] ?? 0} (Value: {d["TotalInventoryValue"] ?? d["totalInventoryValue"] ?? 0})";
                            analyticsLoaded = true;
                        }
                    }
                }

                if (!analyticsLoaded)
                {
                    HttpResponseMessage statsResp = await httpClient.GetAsync(AdminApiBaseUrl + "api/admin/system-stats");
                    if (statsResp.IsSuccessStatusCode)
                    {
                        string statsJson = await statsResp.Content.ReadAsStringAsync();
                        JObject s = JObject.Parse(statsJson);
                        lblStatsSummary.Text =
                            $"Farmers: {s["TotalFarmers"] ?? s["totalFarmers"] ?? 0} | " +
                            $"Suppliers: {s["TotalSuppliers"] ?? s["totalSuppliers"] ?? 0} | " +
                            $"Officers: {s["TotalOfficers"] ?? s["totalOfficers"] ?? 0} | " +
                            $"Pending Requests: {s["PendingRequests"] ?? s["pendingRequests"] ?? 0}";
                    }
                }

                HttpResponseMessage usersResp = await httpClient.GetAsync(AdminApiBaseUrl + "api/admin/users");
                string usersJson = await usersResp.Content.ReadAsStringAsync();

                if (usersResp.IsSuccessStatusCode)
                {
                    var dt = JsonConvert.DeserializeObject<System.Data.DataTable>(usersJson);
                    dgvUsers.DataSource = dt;
                    SetStatus("Stats and users loaded.", false);
                }
                else
                {
                    SetStatus($"Failed to load users (HTTP {(int)usersResp.StatusCode}): {usersJson}", true);
                }
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, true);
            }
            finally
            {
                btnLoadStatsUsers.Enabled = true;
            }
        }

        private void dgvUsers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvUsers.Rows[e.RowIndex].Cells["UserID"] != null)
            {
                txtTargetUserId.Text = dgvUsers.Rows[e.RowIndex].Cells["UserID"].Value?.ToString();
            }
        }

        // 3. Update User Status (PUT api/admin/update-status/{userId})
        private async void btnUpdateStatus_Click(object sender, EventArgs e)
        {
            string token = GetTokenOrWarn();
            if (token == null) return;

            string userId = txtTargetUserId.Text.Trim();
            string newStatus = cmbNewStatus.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(userId))
            {
                SetStatus("Please enter or select a User ID.", true);
                return;
            }

            try
            {
                string endpoint = $"{AdminApiBaseUrl}api/admin/update-status/{Uri.EscapeDataString(userId)}";
                string jsonBody = JsonConvert.SerializeObject(newStatus);

                using (var request = new HttpRequestMessage(HttpMethod.Put, endpoint))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await httpClient.SendAsync(request);
                    string respBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        SetStatus($"User {userId} status updated to '{newStatus}'.", false);
                        btnLoadStatsUsers_Click(sender, e);
                    }
                    else
                    {
                        SetStatus($"Update failed (HTTP {(int)response.StatusCode}): {respBody}", true);
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, true);
            }
        }

        // 4. Delete User (DELETE api/admin/delete-user/{userId})
        private async void btnDeleteUser_Click(object sender, EventArgs e)
        {
            string token = GetTokenOrWarn();
            if (token == null) return;

            string userId = txtTargetUserId.Text.Trim();
            if (string.IsNullOrEmpty(userId))
            {
                SetStatus("Please enter or select a User ID to delete.", true);
                return;
            }

            var confirm = MessageBox.Show($"Delete user '{userId}' permanently?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                string endpoint = $"{AdminApiBaseUrl}api/admin/delete-user/{Uri.EscapeDataString(userId)}";
                using (var request = new HttpRequestMessage(HttpMethod.Delete, endpoint))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    HttpResponseMessage response = await httpClient.SendAsync(request);
                    string respBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        SetStatus($"User {userId} deleted.", false);
                        txtTargetUserId.Clear();
                        btnLoadStatsUsers_Click(sender, e);
                    }
                    else
                    {
                        SetStatus($"Delete failed (HTTP {(int)response.StatusCode}): {respBody}", true);
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, true);
            }
        }

        // 5. Load System Logs (GET api/admin/logs)
        private async void btnLoadLogs_Click(object sender, EventArgs e)
        {
            string token = GetTokenOrWarn();
            if (token == null) return;

            btnLoadLogs.Enabled = false;
            try
            {
                string endpoint = AdminApiBaseUrl + "api/admin/logs";
                using (var request = new HttpRequestMessage(HttpMethod.Get, endpoint))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    HttpResponseMessage response = await httpClient.SendAsync(request);
                    string respBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        JObject obj = JObject.Parse(respBody);
                        var dataToken = obj["data"];
                        dgvLogs.DataSource = dataToken != null
                            ? JsonConvert.DeserializeObject<System.Data.DataTable>(dataToken.ToString())
                            : null;
                        SetStatus("System logs loaded.", false);
                    }
                    else
                    {
                        SetStatus($"Logs failed (HTTP {(int)response.StatusCode}): {respBody}", true);
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, true);
            }
            finally
            {
                btnLoadLogs.Enabled = true;
            }
        }

        // 6. Load Supplier Inventory (GET api/admin/supplier-inventory)
        private async void btnLoadInventory_Click(object sender, EventArgs e)
        {
            string token = GetTokenOrWarn();
            if (token == null) return;

            btnLoadInventory.Enabled = false;
            try
            {
                string endpoint = AdminApiBaseUrl + "api/admin/supplier-inventory";
                using (var request = new HttpRequestMessage(HttpMethod.Get, endpoint))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    HttpResponseMessage response = await httpClient.SendAsync(request);
                    string respBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        JObject obj = JObject.Parse(respBody);
                        var dataToken = obj["data"];
                        dgvInventory.DataSource = dataToken != null
                            ? JsonConvert.DeserializeObject<System.Data.DataTable>(dataToken.ToString())
                            : null;
                        SetStatus("Supplier inventory loaded.", false);
                    }
                    else
                    {
                        SetStatus($"Inventory failed (HTTP {(int)response.StatusCode}): {respBody}", true);
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, true);
            }
            finally
            {
                btnLoadInventory.Enabled = true;
            }
        }
        // 7. Load Expanded Analytics (GET api/admin/analytics)
        private async Task LoadAnalyticsAsync(string token)
        {
            try
            {
                string endpoint = AdminApiBaseUrl + "api/admin/analytics";
                using (var request = new HttpRequestMessage(HttpMethod.Get, endpoint))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    HttpResponseMessage response = await httpClient.SendAsync(request);
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        JObject obj = JObject.Parse(json);
                        var d = obj["data"] ?? obj;

                        lblStatsSummary.Text =
                            $"Farmers: {d["TotalFarmers"] ?? 0} | " +
                            $"Suppliers: {d["TotalSuppliers"] ?? 0} | " +
                            $"Officers: {d["TotalOfficers"] ?? 0} | " +
                            $"Pending Req: {d["PendingRequests"] ?? 0} | " +
                            $"Approved Req: {d["ApprovedRequests"] ?? 0} | " +
                            $"Confirmed Orders: {d["ConfirmedOrders"] ?? 0} | " +
                            $"Quotations: {d["TotalQuotations"] ?? 0} (Accepted: {d["AcceptedQuotations"] ?? 0}) | " +
                            $"Inventory Items: {d["TotalInventoryItems"] ?? 0} (Value: {d["TotalInventoryValue"] ?? 0})";
                    }
                }
            }
            catch { }
        }

        // 8. Load Transactions & Analytics (GET api/admin/transactions + GET api/admin/analytics)
        private async void btnLoadTransactions_Click(object sender, EventArgs e)
        {
            string token = GetTokenOrWarn();
            if (token == null) return;

            btnLoadTransactions.Enabled = false;
            try
            {
                await LoadAnalyticsAsync(token);

                string endpoint = AdminApiBaseUrl + "api/admin/transactions";
                using (var request = new HttpRequestMessage(HttpMethod.Get, endpoint))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    HttpResponseMessage response = await httpClient.SendAsync(request);
                    string respBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        JObject obj = JObject.Parse(respBody);
                        var dataToken = obj["data"];
                        dgvTransactions.DataSource = dataToken != null
                            ? JsonConvert.DeserializeObject<DataTable>(dataToken.ToString())
                            : null;
                        SetStatus("Transactions and analytics loaded.", false);
                    }
                    else
                    {
                        SetStatus($"Transactions failed (HTTP {(int)response.StatusCode}): {respBody}", true);
                    }
                }
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, true);
            }
            finally
            {
                btnLoadTransactions.Enabled = true;
            }
        }

        private void txtFullName_TextChanged(object sender, EventArgs e)
        {

        }
        // Export loaded grids and summary label to an Excel (.xlsx) workbook
        private void btnExportExcel_Click(object sender, EventArgs e)
        {
            bool hasAnyGridData =
                (dgvUsers != null && dgvUsers.Rows.Count > 0) ||
                (dgvLogs != null && dgvLogs.Rows.Count > 0) ||
                (dgvInventory != null && dgvInventory.Rows.Count > 0) ||
                (dgvTransactions != null && dgvTransactions.Rows.Count > 0);

            if (!hasAnyGridData)
            {
                SetStatus("Please load data from the APIs first before exporting to Excel.", true);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Excel Workbook (*.xlsx)|*.xlsx";
                sfd.FileName = $"AgriConnect_Admin_Report_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (var workbook = new XLWorkbook())
                        {
                            var summaryWs = workbook.Worksheets.Add("Summary");
                            summaryWs.Cell(1, 1).Value = "AgriConnect Admin Report";
                            summaryWs.Cell(1, 1).Style.Font.Bold = true;
                            summaryWs.Cell(1, 1).Style.Font.FontSize = 14;

                            summaryWs.Cell(2, 1).Value = "Generated At";
                            summaryWs.Cell(2, 2).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                            summaryWs.Cell(3, 1).Value = "Analytics Summary";
                            summaryWs.Cell(3, 2).Value = lblStatsSummary?.Text ?? string.Empty;
                            summaryWs.Columns().AdjustToContents();

                            AddGridToWorksheet(workbook, dgvUsers, "Users");
                            AddGridToWorksheet(workbook, dgvLogs, "System Logs");
                            AddGridToWorksheet(workbook, dgvInventory, "Supplier Inventory");
                            AddGridToWorksheet(workbook, dgvTransactions, "Transactions");

                            workbook.SaveAs(sfd.FileName);
                        }

                        SetStatus("Excel report exported successfully: " + Path.GetFileName(sfd.FileName), false);
                        MessageBox.Show("Excel report Successfully Exported!", "Export Success",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        SetStatus("Excel export failed: " + ex.Message, true);
                        MessageBox.Show("Failed to export Excel report :\n" + ex.Message, "Export Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void AddGridToWorksheet(XLWorkbook workbook, DataGridView grid, string sheetName)
        {
            if (grid == null || grid.Rows.Count == 0) return;

            var ws = workbook.Worksheets.Add(sheetName);

            int colIndex = 1;
            foreach (DataGridViewColumn col in grid.Columns)
            {
                if (!col.Visible) continue;
                ws.Cell(1, colIndex).Value = col.HeaderText;
                ws.Cell(1, colIndex).Style.Font.Bold = true;
                ws.Cell(1, colIndex).Style.Fill.BackgroundColor = XLColor.FromHtml("#1B3620");
                ws.Cell(1, colIndex).Style.Font.FontColor = XLColor.White;
                colIndex++;
            }

            int rowIndex = 2;
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;

                colIndex = 1;
                foreach (DataGridViewColumn col in grid.Columns)
                {
                    if (!col.Visible) continue;
                    object cellVal = row.Cells[col.Index].Value;
                    ws.Cell(rowIndex, colIndex).Value = cellVal != null ? cellVal.ToString() : string.Empty;
                    colIndex++;
                }
                rowIndex++;
            }

            ws.Columns().AdjustToContents();
        }
    }
}