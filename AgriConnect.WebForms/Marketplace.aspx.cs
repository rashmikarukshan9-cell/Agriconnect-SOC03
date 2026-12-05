using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AgriConnect.WebForms
{
    public partial class Marketplace : Page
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
        private string OfficerApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["OfficerApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url) ? "http://localhost:55101/" : (url.EndsWith("/") ? url : url + "/");
            }
        }

        private string FeedbackApiBaseUrl
        {
            get
            {
                string url = ConfigurationManager.AppSettings["FeedbackApiBaseUrl"];
                return string.IsNullOrWhiteSpace(url) ? "http://localhost:59877/" : (url.EndsWith("/") ? url : url + "/");
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(LoadPageDataAsync));
            }
        }

        private async Task LoadPageDataAsync()
        {
            await LoadListingsAsync(txtSearch.Text.Trim());
            await LoadFeedbacksAsync();
            try
            {
                var fbService = new FeedbackAsmxRef.FeedbackUtilityService();
                lblAsmxFeedbackList.Text = fbService.GetFeedbackServiceStatus();
            }
            catch
            {
                lblAsmxFeedbackList.Text = string.Empty;
            }


        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(() => LoadListingsAsync(txtSearch.Text.Trim())));
        }

        protected void btnReset_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty;
            RegisterAsyncTask(new PageAsyncTask(() => LoadListingsAsync(string.Empty)));
        }

        protected void btnSubmitFeedback_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(SubmitFeedbackAsync));
        }
        protected void btnSendComplaint_Click(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(SubmitComplaintAsync));
        }

        private async Task SubmitComplaintAsync()
        {
            lblComplaintStatus.Text = string.Empty;
            lblComplaintStatus.CssClass = string.Empty;

            string name = txtComplaintName.Text.Trim();
            string email = txtComplaintEmail.Text.Trim();
            string role = ddlComplaintRole.SelectedValue;
            int rating = Convert.ToInt32(ddlComplaintRating.SelectedValue);
            string complaintText = txtComplaintText.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(complaintText))
            {
                lblComplaintStatus.CssClass = "msg-error";
                lblComplaintStatus.Text = "Please enter your name, email, and complaint.";
                return;
            }

            try
            {
                var payload = new
                {
                    ComplainantName = name,
                    Email = email,
                    Role = role,
                    Rating = rating,
                    Subject = "Marketplace Complaint",
                    Description = complaintText
                };

                string jsonPayload = JsonConvert.SerializeObject(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                string endpoint = OfficerApiBaseUrl + "api/officer/complaints";
                HttpResponseMessage response = await httpClient.PostAsync(endpoint, content);

                if (response.IsSuccessStatusCode)
                {
                    txtComplaintName.Text = string.Empty;
                    txtComplaintEmail.Text = string.Empty;
                    txtComplaintText.Text = string.Empty;
                    ddlComplaintRole.SelectedIndex = 0;
                    ddlComplaintRating.SelectedIndex = 0;
                    lblComplaintStatus.CssClass = "msg-success";
                    lblComplaintStatus.Text = "Complaint sent to Officer successfully!";
                    await LoadFeedbacksAsync();
                }
                else
                {
                    string errBody = await response.Content.ReadAsStringAsync();
                    lblComplaintStatus.CssClass = "msg-error";
                    lblComplaintStatus.Text = "Could not send complaint (HTTP " + (int)response.StatusCode + "): " + errBody;
                }
            }
            catch (Exception ex)
            {
                lblComplaintStatus.CssClass = "msg-error";
                lblComplaintStatus.Text = "Error sending complaint: " + ex.Message;
            }
        }

        private async Task LoadListingsAsync(string searchTerm)
        {
            lblMarketplaceMessage.Text = string.Empty;

            try
            {
                string endpoint = FarmerApiBaseUrl + "api/farmer/marketplace";
                HttpResponseMessage response = await httpClient.GetAsync(endpoint);

                if (!response.IsSuccessStatusCode)
                {
                    lblMarketplaceMessage.CssClass = "msg-error";
                    lblMarketplaceMessage.Text = "Unable to load marketplace items (HTTP " + (int)response.StatusCode + ").";
                    rptListings.DataSource = null;
                    rptListings.DataBind();
                    return;
                }

                string json = await response.Content.ReadAsStringAsync();
                var allListings = JsonConvert.DeserializeObject<List<MarketplaceCropDto>>(json) ?? new List<MarketplaceCropDto>();

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    string q = searchTerm.ToLowerInvariant();
                    allListings = allListings.Where(x =>
                        (!string.IsNullOrEmpty(x.CropName) && x.CropName.ToLowerInvariant().Contains(q)) ||
                        (!string.IsNullOrEmpty(x.FarmerName) && x.FarmerName.ToLowerInvariant().Contains(q)) ||
                        (!string.IsNullOrEmpty(x.CropID) && x.CropID.ToLowerInvariant().Contains(q)) ||
                        (!string.IsNullOrEmpty(x.FarmerID) && x.FarmerID.ToLowerInvariant().Contains(q))
                    ).ToList();
                }

                if (allListings.Count == 0)
                {
                    lblMarketplaceMessage.CssClass = "msg-error";
                    lblMarketplaceMessage.Text = "No matching crop listings found.";
                }

                rptListings.DataSource = allListings;
                rptListings.DataBind();
            }
            catch (Exception ex)
            {
                lblMarketplaceMessage.CssClass = "msg-error";
                lblMarketplaceMessage.Text = "Error loading marketplace listings: " + ex.Message;
            }
        }

        private async Task LoadFeedbacksAsync()
        {
            lblFeedbackListError.Text = string.Empty;

            try
            {
                string endpoint = FeedbackApiBaseUrl + "api/feedback/all";
                HttpResponseMessage response = await httpClient.GetAsync(endpoint);

                if (!response.IsSuccessStatusCode)
                {
                    lblFeedbackListError.Text = "Could not load feedback list (HTTP " + (int)response.StatusCode + ").";
                    return;
                }

                string json = await response.Content.ReadAsStringAsync();
                var wrapper = JsonConvert.DeserializeObject<FeedbackApiListResponse>(json);

                List<FeedbackEntryDto> items = (wrapper != null && wrapper.Data != null)
                     ? wrapper.Data
                     : (JsonConvert.DeserializeObject<List<FeedbackEntryDto>>(json) ?? new List<FeedbackEntryDto>());

                var publicFeedbacks = items
                    .Where(x => string.IsNullOrWhiteSpace(x.Comment) ||
                                !x.Comment.TrimStart().StartsWith("[COMPLAINT]", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var fb in publicFeedbacks)
                {
                    if (!string.IsNullOrWhiteSpace(fb.SubmittedAt) &&
                        DateTime.TryParse(fb.SubmittedAt, out DateTime parsedDate))
                    {
                        fb.SubmittedAt = parsedDate.ToString("yyyy-MM-dd HH:mm");
                    }
                }

                rptFeedbacks.DataSource = publicFeedbacks;
                rptFeedbacks.DataBind();
            }
            catch (Exception ex)
            {
                lblFeedbackListError.Text = "Error loading feedback: " + ex.Message;
            }
        }

        private async Task SubmitFeedbackAsync()
        {
            lblFeedbackStatus.Text = string.Empty;

            string name = txtFbName.Text.Trim();
            string role = ddlFbRole.SelectedValue;
            int rating = Convert.ToInt32(ddlRating.SelectedValue);
            string comment = txtComment.Text.Trim();

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(comment))
            {
                lblFeedbackStatus.CssClass = "msg-error";
                lblFeedbackStatus.Text = "Please enter your name and comment.";
                return;
            }

            try
            {
                var payload = new
                {
                    UserName = name,
                    UserRole = role,
                    Rating = rating,
                    Comment = comment
                };

                string jsonPayload = JsonConvert.SerializeObject(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                string endpoint = FeedbackApiBaseUrl + "api/feedback/submit";
                HttpResponseMessage response = await httpClient.PostAsync(endpoint, content);

                if (response.IsSuccessStatusCode)
                {
                    try
                    {
                        var fbService = new FeedbackAsmxRef.FeedbackUtilityService();
                        lblAsmxFeedbackList.Text = fbService.FormatFeedbackRecord(
                            "FB-NEW",
                            name,
                            role,
                            rating,
                            comment
                        );
                    }
                    catch
                    {
                        // ASMX service unavailable handled safely
                    }
                    txtFbName.Text = string.Empty;
                    txtComment.Text = string.Empty;
                    lblFeedbackStatus.CssClass = "msg-success";
                    lblFeedbackStatus.Text = "Thank you! Your feedback has been posted.";
                    await LoadFeedbacksAsync();
                }
                else
                {
                    lblFeedbackStatus.CssClass = "msg-error";
                    lblFeedbackStatus.Text = "Could not submit feedback (HTTP " + (int)response.StatusCode + ").";
                }
            }
            catch (Exception ex)
            {
                lblFeedbackStatus.CssClass = "msg-error";
                lblFeedbackStatus.Text = "Error submitting feedback: " + ex.Message;
            }
        }

        protected string GetCropImageUrl(object photoPathObj)
        {
            string path = photoPathObj != null ? photoPathObj.ToString().Trim() : string.Empty;

            if (string.IsNullOrWhiteSpace(path))
            {
                return ResolveUrl("~/Images/default-crop.jpg");
            }

            if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }

            path = path.TrimStart('~', '/');
            return ResolveUrl("~/" + path);
        }

    }


    public class MarketplaceCropDto
    {
        public string CropID { get; set; }
        public string FarmerID { get; set; }
        public string FarmerName { get; set; }
        public string CropName { get; set; }
        public decimal PricePerUnit { get; set; }
        public int Quantity { get; set; }
        public string Unit { get; set; }
        public string ContactNumber { get; set; }
        public string PhotoPath { get; set; }
    }

    public class FeedbackApiListResponse
    {
        public bool Success { get; set; }
        public List<FeedbackEntryDto> Data { get; set; }
    }

    public class FeedbackEntryDto
    {
        public string FeedbackID { get; set; }
        public string UserID { get; set; }
        public string UserName { get; set; }
        public string UserRole { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; }
        public string SubmittedAt { get; set; }
    }
}