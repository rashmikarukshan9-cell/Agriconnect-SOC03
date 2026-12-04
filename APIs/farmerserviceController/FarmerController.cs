using AgriConnect.FarmerServvice.Models;
using BCrypt.Net;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Web.Http.Cors;
using System.Web.UI.WebControls;


namespace AgriConnect.FarmerServvice.Controllers
{
    [EnableCors(origins: "*", headers: "*", methods: "*")]
    [RoutePrefix("api/farmer")]
    public class FarmerController : ApiController
    {
        private string connStr = ConfigurationManager.ConnectionStrings["AgriConnectConn"].ConnectionString;

        private static readonly HttpClient _httpClient = new HttpClient
        {
            BaseAddress = new Uri(ConfigurationManager.AppSettings["AgriConnectApiBaseUrl"] ?? "https://localhost:56445/")
        };

        private static readonly HttpClient _supplierHttpClient = new HttpClient
        {
            BaseAddress = new Uri(ConfigurationManager.AppSettings["SupplierServiceBaseUrl"] ?? "https://localhost:58602/")
        };

        private (string FullName, string Phone) GetFarmerContactFromApi(string farmerId)
        {
            if (string.IsNullOrWhiteSpace(farmerId)) return ("", "");

            try
            {
                var response = _httpClient.GetAsync($"api/farmer/profile/{farmerId}").Result;
                if (!response.IsSuccessStatusCode) return ("", "");

                dynamic profile = response.Content.ReadAsAsync<dynamic>().Result;
                string name = profile?.FullName != null ? (string)profile.FullName : "";
                string phone = profile?.Phone != null ? (string)profile.Phone : "";
                return (name, phone);
            }
            catch
            {
                return ("", "");
            }
        }

        private HashSet<string> GetFarmerRequestIdsFromApi(string farmerId)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(farmerId)) return ids;

            try
            {
                var response = _httpClient.GetAsync($"api/farmer/requests/{farmerId}").Result;
                if (!response.IsSuccessStatusCode) return ids;

                dynamic reqList = response.Content.ReadAsAsync<dynamic>().Result;
                if (reqList != null)
                {
                    foreach (var r in reqList)
                    {
                        string reqId = r?.RequestID != null ? (string)r.RequestID : "";
                        if (!string.IsNullOrWhiteSpace(reqId))
                        {
                            ids.Add(reqId);
                        }
                    }
                }
            }
            catch
            {
                // Fallback empty set if service call fails
            }

            return ids;
        }

        private List<dynamic> GetQuotationsByRequestFromApi(string requestId)
        {
            var result = new List<dynamic>();
            if (string.IsNullOrWhiteSpace(requestId)) return result;

            try
            {
                var response = _supplierHttpClient.GetAsync($"api/supplier/quotations-by-request/{requestId}").Result;
                if (!response.IsSuccessStatusCode) return result;

                dynamic payload = response.Content.ReadAsAsync<dynamic>().Result;
                var list = payload?.data ?? payload;
                if (list != null)
                {
                    foreach (var q in list)
                    {
                        result.Add(q);
                    }
                }
            }
            catch
            {
                // Fallback empty list
            }

            return result;
        }

        private dynamic GetQuotationByIdFromApi(string quotationId)
        {
            if (string.IsNullOrWhiteSpace(quotationId)) return null;

            try
            {
                var response = _supplierHttpClient.GetAsync($"api/supplier/quotation/{quotationId}").Result;
                if (!response.IsSuccessStatusCode) return null;

                dynamic payload = response.Content.ReadAsAsync<dynamic>().Result;
                return payload?.data ?? payload;
            }
            catch
            {
                return null;
            }
        }

        private bool UpdateQuotationStatusViaApi(string quotationId, string newStatus)
        {
            try
            {
                var content = new StringContent($"\"{newStatus}\"", System.Text.Encoding.UTF8, "application/json");
                var response = _supplierHttpClient.PutAsync($"api/supplier/quotation-status/{quotationId}", content).Result;
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        [HttpGet]
        [Route("profile/{farmerId}")]
        public IHttpActionResult GetFarmerProfile(string farmerId)
        {
            if (string.IsNullOrWhiteSpace(farmerId))
            {
                return BadRequest("Farmer ID is required.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT FarmerID, FullName, Email, Phone, Category, Status FROM Farmers WHERE FarmerID = @FarmerID";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@FarmerID", farmerId);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return Ok(new
                            {
                                FarmerID = reader["FarmerID"] != DBNull.Value ? reader["FarmerID"].ToString() : "",
                                FullName = reader["FullName"] != DBNull.Value ? reader["FullName"].ToString() : "",
                                Email = reader["Email"] != DBNull.Value ? reader["Email"].ToString() : "",
                                Phone = reader["Phone"] != DBNull.Value ? reader["Phone"].ToString() : "",
                                Category = reader["Category"] != DBNull.Value ? reader["Category"].ToString() : "",
                                Status = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : ""
                            });
                        }
                    }
                }
            }

            return NotFound();
        }

        [HttpGet]
        [Route("requests/{farmerId}")]
        public IHttpActionResult GetFarmerRequests(string farmerId)
        {
            if (string.IsNullOrWhiteSpace(farmerId))
            {
                return BadRequest("Farmer ID is required.");
            }

            var requests = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT RequestID, FarmerID, SupplierID, ItemName, RequestedQty, DeliveryLocation, PreferredDate, Status " +
                               "FROM SupplyRequests WHERE FarmerID = @FarmerID";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@FarmerID", farmerId);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            requests.Add(new
                            {
                                RequestID = reader["RequestID"] != DBNull.Value ? reader["RequestID"].ToString() : "",
                                FarmerID = reader["FarmerID"] != DBNull.Value ? reader["FarmerID"].ToString() : "",
                                SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                ItemName = reader["ItemName"] != DBNull.Value ? reader["ItemName"].ToString() : "",
                                RequestedQty = reader["RequestedQty"] != DBNull.Value ? Convert.ToInt32(reader["RequestedQty"]) : 0,
                                DeliveryLocation = reader["DeliveryLocation"] != DBNull.Value ? reader["DeliveryLocation"].ToString() : "",
                                PreferredDate = reader["PreferredDate"] != DBNull.Value ? reader["PreferredDate"].ToString() : "",
                                Status = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : ""
                            });
                        }
                    }
                }
            }

            return Ok(requests);
        }

        [HttpPost]
        [Route("register")]
        public IHttpActionResult RegisterFarmer([FromBody] Farmer farmer)
        {
            if (farmer == null || !ModelState.IsValid)
            {
                return BadRequest("Invalid farmer registration data.");
            }

            if (string.IsNullOrEmpty(farmer.FarmerID))
            {
                farmer.FarmerID = "F-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper();
            }

            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(farmer.Password);

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "INSERT INTO Farmers (FarmerID, FullName, Email, Password, Phone, Category, Status) VALUES (@FarmerID, @FullName, @Email, @Password, @Phone, @Category, @Status)";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@FarmerID", farmer.FarmerID);
                    cmd.Parameters.AddWithValue("@FullName", (object)farmer.FullName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Email", (object)farmer.Email ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Password", hashedPassword);
                    cmd.Parameters.AddWithValue("@Phone", (object)farmer.ContactNumber ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Category", (object)farmer.Category ?? "General");
                    cmd.Parameters.AddWithValue("@Status", "Active");

                    conn.Open();
                    string checkEmailQuery = "SELECT COUNT(1) FROM Farmers WHERE Email = @Email";
                    using (SqlCommand checkCmd = new SqlCommand(checkEmailQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Email", farmer.Email);
                        if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                        {
                            return Content(HttpStatusCode.Conflict, new { success = false, message = "This email is already registered as a Farmer." });
                        }
                    }
                    cmd.ExecuteNonQuery();
                }
            }
            farmer.Password = null;
            return Ok(new
            {
                success = true,
                message = "Farmer registered successfully!",
                data = farmer
            });
        }

        // 2. Farmer Login API
        [HttpPost]
        [Route("login")]
        public IHttpActionResult FarmerLogin([FromBody] FarmerLoginModel credentials)
        {
            if (credentials == null || string.IsNullOrEmpty(credentials.Email) || string.IsNullOrEmpty(credentials.Password))
            {
                return BadRequest("Email and Password are required.");
            }

            bool isValidFarmer = false;
            string dbHashedPassword = string.Empty;
            string dbFarmerId = string.Empty;
            string dbFarmerName = string.Empty;
            string dbStatus = string.Empty;
            bool userExists = false;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT FarmerID, FullName, Password, Status FROM Farmers WHERE Email = @Email";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", credentials.Email);

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            dbFarmerId = reader["FarmerID"] != DBNull.Value ? reader["FarmerID"].ToString() : string.Empty;
                            dbFarmerName = reader["FullName"] != DBNull.Value ? reader["FullName"].ToString() : string.Empty;
                            dbHashedPassword = reader["Password"] != DBNull.Value ? reader["Password"].ToString() : string.Empty;
                            dbStatus = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : "Active";
                            userExists = true;
                        }
                    }
                }
            }

            if (userExists)
            {
                if (dbStatus != "Active")
                {
                    return Content(HttpStatusCode.Forbidden, new { success = false, message = "Your account is suspended." });
                }

                bool isPasswordValid = false;
                try
                {
                    isPasswordValid = BCrypt.Net.BCrypt.Verify(credentials.Password, dbHashedPassword);
                }
                catch
                {
                    isPasswordValid = (credentials.Password == dbHashedPassword);
                }

                if (isPasswordValid)
                {
                    isValidFarmer = true;
                }
            }

            if (isValidFarmer)
            {
                return Ok(new
                {
                    success = true,
                    message = "Farmer login successful!",
                    role = "Farmer",
                    farmerId = dbFarmerId,
                    farmerName = dbFarmerName,
                    token = "farmer-secure-token-xyz"
                });
            }

            return Content(HttpStatusCode.Unauthorized, new { success = false, message = "Invalid farmer credentials." });
        }

        // 3. Submit Supply Request (Without Qty and Date restrictions)
        [HttpPost]
        [Route("supply-request/{farmerId}")]
        public IHttpActionResult SubmitRequest(string farmerId, [FromBody] SupplyRequest request)
        {
            if (request == null || string.IsNullOrEmpty(farmerId) || string.IsNullOrEmpty(request.ItemName))
            {
                return BadRequest("FarmerID and ItemName are required.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                // 1. Farmer Existence Check: 
                string checkFarmerQuery = "SELECT COUNT(1) FROM Farmers WHERE FarmerID = @FarmerID AND Status = 'Active'";
                using (SqlCommand farmerCmd = new SqlCommand(checkFarmerQuery, conn))
                {
                    farmerCmd.Parameters.AddWithValue("@FarmerID", farmerId);
                    if (Convert.ToInt32(farmerCmd.ExecuteScalar()) == 0)
                    {
                        return Content(HttpStatusCode.Unauthorized, new
                        {
                            success = false,
                            message = "Invalid or inactive Farmer ID."
                        });
                    }
                }

                // 2. Supplier Existence Check: 
                if (!string.IsNullOrEmpty(request.SupplierID))
                {
                    string checkSupplierQuery = "SELECT COUNT(1) FROM Suppliers WHERE SupplierID = @SupplierID";
                    using (SqlCommand supCmd = new SqlCommand(checkSupplierQuery, conn))
                    {
                        supCmd.Parameters.AddWithValue("@SupplierID", request.SupplierID);
                        if (Convert.ToInt32(supCmd.ExecuteScalar()) == 0)
                        {
                            return BadRequest("The specified Supplier does not exist.");
                        }
                    }
                }

                if (string.IsNullOrEmpty(request.RequestID))
                {
                    request.RequestID = "R-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper();
                }
                request.FarmerID = farmerId;

                bool hasRegionalSuppliers = false;
                if (string.IsNullOrWhiteSpace(request.SupplierID) && !string.IsNullOrWhiteSpace(request.DeliveryLocation))
                {
                    string checkRegionalSupQuery = @"
                        SELECT COUNT(1) FROM Suppliers 
                        WHERE Status = 'Active' 
                          AND Location IS NOT NULL 
                          AND LTRIM(RTRIM(LOWER(Location))) = LTRIM(RTRIM(LOWER(@Location)))";

                    using (SqlCommand regCmd = new SqlCommand(checkRegionalSupQuery, conn))
                    {
                        regCmd.Parameters.AddWithValue("@Location", request.DeliveryLocation.Trim());
                        hasRegionalSuppliers = Convert.ToInt32(regCmd.ExecuteScalar()) > 0;
                    }
                }

                string query = "INSERT INTO SupplyRequests (RequestID, FarmerID, SupplierID, ItemName, RequestedQty, DeliveryLocation, PreferredDate, Status, IsNotified, NotifiedAt) " +
                               "VALUES (@RequestID, @FarmerID, @SupplierID, @ItemName, @RequestedQty, @DeliveryLocation, @PreferredDate, 'Pending', @IsNotified, @NotifiedAt)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@RequestID", request.RequestID);
                    cmd.Parameters.AddWithValue("@FarmerID", farmerId);
                    cmd.Parameters.AddWithValue("@SupplierID", (object)request.SupplierID ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ItemName", request.ItemName);
                    cmd.Parameters.AddWithValue("@RequestedQty", request.RequestedQty);
                    cmd.Parameters.AddWithValue("@DeliveryLocation", (object)request.DeliveryLocation ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@PreferredDate", (object)request.PreferredDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@IsNotified", hasRegionalSuppliers ? 1 : 0);
                    cmd.Parameters.AddWithValue("@NotifiedAt", hasRegionalSuppliers ? (object)DateTime.Now : DBNull.Value);

                    cmd.ExecuteNonQuery();

                    string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                    using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                    {
                        logCmd.Parameters.AddWithValue("@UserID", farmerId);
                        logCmd.Parameters.AddWithValue("@Action", "SUBMIT_SUPPLY_REQUEST");
                        logCmd.Parameters.AddWithValue("@Description", $"Farmer {farmerId} created supply request {request.RequestID} for {request.ItemName}.");
                        logCmd.ExecuteNonQuery();
                    }
                }
            }

            return Ok(new
            {
                success = true,
                message = "Supply request sent successfully!",
                data = request
            });
        }

        // 4. Add Crop to Marketplace
        [HttpPost]
        [Route("marketplace/add")]
        public IHttpActionResult AddCropListing([FromBody] CropListing listing)
        {
            if (listing == null || string.IsNullOrEmpty(listing.FarmerID) || string.IsNullOrEmpty(listing.CropName))
            {
                return BadRequest("Invalid listing data. FarmerID and CropName are required.");
            }

            if (string.IsNullOrEmpty(listing.CropID))
            {
                listing.CropID = "CR-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper();
            }
            string photoPath = string.IsNullOrWhiteSpace(listing.PhotoPath) ? "Images/default-crop.jpg" : listing.PhotoPath.Trim();
            listing.PhotoPath = photoPath;
            string unit = string.IsNullOrWhiteSpace(listing.Unit) ? "Kg" : listing.Unit.Trim();
            listing.Unit = unit;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "INSERT INTO CropListings (CropID, FarmerID, CropName, Quantity, Unit, PricePerUnit,PhotoPath, Status) " +
                               "VALUES (@CropID, @FarmerID, @CropName, @Quantity, @Unit, @PricePerUnit,@PhotoPath, 'Available')";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CropID", listing.CropID);
                    cmd.Parameters.AddWithValue("@FarmerID", (object)listing.FarmerID ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@CropName", (object)listing.CropName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Quantity", listing.Quantity);
                    cmd.Parameters.AddWithValue("@Unit", unit);
                    cmd.Parameters.AddWithValue("@PricePerUnit", listing.PricePerUnit);
                    cmd.Parameters.AddWithValue("@PhotoPath", photoPath);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }

            return Ok(new
            {
                success = true,
                message = "Crop listed on marketplace and saved to database successfully!",
                data = listing
            });
        }

        // 5. Get Marketplace Listings
        [HttpGet]
        [Route("marketplace")]
        public IHttpActionResult GetMarketplaceListings()
        {
            var listings = new List<CropListing>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT CropID, FarmerID, CropName, PricePerUnit, Quantity, Unit, PhotoPath " +
                               "FROM CropListings WHERE Status = 'Available'";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string dbPhoto = reader["PhotoPath"] != DBNull.Value ? reader["PhotoPath"].ToString() : "";


                            listings.Add(new CropListing
                            {
                                CropID = reader["CropID"] != DBNull.Value ? reader["CropID"].ToString() : "",
                                FarmerID = reader["FarmerID"] != DBNull.Value ? reader["FarmerID"].ToString() : "",
                                FarmerName = "",
                                CropName = reader["CropName"] != DBNull.Value ? reader["CropName"].ToString() : "",
                                PricePerUnit = reader["PricePerUnit"] != DBNull.Value ? Convert.ToDecimal(reader["PricePerUnit"]) : 0,
                                Quantity = reader["Quantity"] != DBNull.Value ? Convert.ToInt32(reader["Quantity"]) : 0,
                                ContactNumber = "",
                                Unit = reader["Unit"] != DBNull.Value ? reader["Unit"].ToString() : "Kg",
                                PhotoPath = string.IsNullOrWhiteSpace(dbPhoto) ? "Images/default-crop.jpg" : dbPhoto
                            });
                        }
                    }
                }
            }

            var contactCache = new Dictionary<string, (string Name, string Phone)>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in listings)
            {
                if (!contactCache.ContainsKey(item.FarmerID))
                {
                    contactCache[item.FarmerID] = GetFarmerContactFromApi(item.FarmerID);
                }

                item.FarmerName = contactCache[item.FarmerID].Name;
                item.ContactNumber = contactCache[item.FarmerID].Phone;
            }

            return Ok(listings);
        }

        // 6. Get Officer Approved Quotations for a Specific Farmer
        [HttpGet]
        [Route("approved-quotations/{farmerId}")]
        public IHttpActionResult GetApprovedQuotationsForFarmer(string farmerId)
        {
            var approvedQuotations = new List<object>();
            var farmerRequestIds = GetFarmerRequestIdsFromApi(farmerId);

            foreach (var reqId in farmerRequestIds)
            {
                foreach (var q in GetQuotationsByRequestFromApi(reqId))
                {
                    string status = q?.Status != null ? (string)q.Status : "";
                    if (string.Equals(status, "Approved by Officer", StringComparison.OrdinalIgnoreCase))
                    {
                        approvedQuotations.Add(new
                        {
                            QuotationID = q?.QuotationID != null ? (string)q.QuotationID : "",
                            SupplierID = q?.SupplierID != null ? (string)q.SupplierID : "",
                            RequestID = reqId,
                            ProposedPrice = q?.ProposedPrice != null ? Convert.ToDecimal(q.ProposedPrice) : 0m,
                            StockQuantity = q?.StockQuantity != null ? Convert.ToInt32(q.StockQuantity) : 0,
                            DeliveryEstimate = q?.DeliveryEstimate != null ? (string)q.DeliveryEstimate : "",
                            Status = status
                        });
                    }
                }
            }

            return Ok(new
            {
                success = true,
                message = "Retrieved approved quotations for the specific farmer successfully.",
                data = approvedQuotations
            });
        }

        // 7. Get All Quotations and Statuses for a Specific Farmer
        [HttpGet]
        [Route("quotations/{farmerId}")]
        public IHttpActionResult GetAllQuotationsForFarmer(string farmerId)
        {
            var farmerQuotations = new List<object>();
            var allowedStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Approved by Officer",
                "Accepted by Farmer",
                "Declined by Farmer"
            };

            var farmerRequestIds = GetFarmerRequestIdsFromApi(farmerId);

            foreach (var reqId in farmerRequestIds)
            {
                foreach (var q in GetQuotationsByRequestFromApi(reqId))
                {
                    string status = q?.Status != null ? (string)q.Status : "";
                    if (allowedStatuses.Contains(status))
                    {
                        farmerQuotations.Add(new
                        {
                            QuotationID = q?.QuotationID != null ? (string)q.QuotationID : "",
                            SupplierID = q?.SupplierID != null ? (string)q.SupplierID : "",
                            RequestID = reqId,
                            ProposedPrice = q?.ProposedPrice != null ? Convert.ToDecimal(q.ProposedPrice) : 0m,
                            StockQuantity = q?.StockQuantity != null ? Convert.ToInt32(q.StockQuantity) : 0,
                            DeliveryEstimate = q?.DeliveryEstimate != null ? (string)q.DeliveryEstimate : "",
                            Status = status
                        });
                    }
                }
            }

            return Ok(new
            {
                success = true,
                message = "Retrieved all quotations and their statuses for the farmer successfully.",
                data = farmerQuotations
            });
        }

        // 8. Confirm Quotation by Farmer (Accept) - Guarded Update
        [HttpPut]
        [Route("confirm-quotation/{quotationId}/{farmerId}")]
        public IHttpActionResult ConfirmQuotationByFarmer(string quotationId, string farmerId)
        {
            if (string.IsNullOrEmpty(quotationId) || string.IsNullOrEmpty(farmerId))
            {
                return BadRequest("Quotation ID and Farmer ID are required.");
            }

            dynamic quotation = GetQuotationByIdFromApi(quotationId);
            if (quotation == null)
            {
                return Content(HttpStatusCode.NotFound, new
                {
                    success = false,
                    message = "Quotation not found, not yours, or not waiting for farmer confirmation."
                });
            }

            string reqId = quotation?.RequestID != null ? (string)quotation.RequestID : "";
            string qStatus = quotation?.Status != null ? (string)quotation.Status : "";
            var farmerRequestIds = GetFarmerRequestIdsFromApi(farmerId);

            if (string.IsNullOrWhiteSpace(reqId) ||
                !farmerRequestIds.Contains(reqId) ||
                !string.Equals(qStatus, "Approved by Officer", StringComparison.OrdinalIgnoreCase))
            {
                return Content(HttpStatusCode.NotFound, new
                {
                    success = false,
                    message = "Quotation not found, not yours, or not waiting for farmer confirmation."
                });
            }

            bool updated = UpdateQuotationStatusViaApi(quotationId, "Accepted by Farmer");
            if (!updated)
            {
                return Content(HttpStatusCode.InternalServerError, new
                {
                    success = false,
                    message = "Failed to update quotation status via service API."
                });
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string q2 = "UPDATE SupplyRequests SET Status = 'Order Confirmed' WHERE RequestID = @RequestID AND FarmerID = @FarmerID";
                using (SqlCommand cmd2 = new SqlCommand(q2, conn))
                {
                    cmd2.Parameters.AddWithValue("@RequestID", reqId);
                    cmd2.Parameters.AddWithValue("@FarmerID", farmerId);
                    cmd2.ExecuteNonQuery();
                }
            }

            foreach (var otherQ in GetQuotationsByRequestFromApi(reqId))
            {
                string otherId = otherQ?.QuotationID != null ? (string)otherQ.QuotationID : "";
                string otherStatus = otherQ?.Status != null ? (string)otherQ.Status : "";
                if (!string.IsNullOrWhiteSpace(otherId) &&
                    !string.Equals(otherId, quotationId, StringComparison.OrdinalIgnoreCase) &&
                    (string.Equals(otherStatus, "Approved by Officer", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(otherStatus, "Pending", StringComparison.OrdinalIgnoreCase)))
                {
                    UpdateQuotationStatusViaApi(otherId, "Declined by Farmer");
                }
            }

            return Ok(new
            {
                success = true,
                message = "Quotation accepted and confirmed by farmer successfully! Status updated to 'Accepted by Farmer'."
            });
        }

        // 9. Decline Quotation by Farmer (Reject) - Guarded Update
        [HttpPut]
        [Route("decline-quotation/{quotationId}/{farmerId}")]
        public IHttpActionResult DeclineQuotationByFarmer(string quotationId, string farmerId)
        {
            if (string.IsNullOrEmpty(quotationId) || string.IsNullOrEmpty(farmerId))
            {
                return BadRequest("Quotation ID and Farmer ID are required.");
            }

            dynamic quotation = GetQuotationByIdFromApi(quotationId);
            if (quotation == null)
            {
                return Content(HttpStatusCode.NotFound, new
                {
                    success = false,
                    message = "Quotation not found, not yours, or not waiting for farmer confirmation."
                });
            }

            string reqId = quotation?.RequestID != null ? (string)quotation.RequestID : "";
            string qStatus = quotation?.Status != null ? (string)quotation.Status : "";
            var farmerRequestIds = GetFarmerRequestIdsFromApi(farmerId);

            if (string.IsNullOrWhiteSpace(reqId) ||
                !farmerRequestIds.Contains(reqId) ||
                !string.Equals(qStatus, "Approved by Officer", StringComparison.OrdinalIgnoreCase))
            {
                return Content(HttpStatusCode.NotFound, new
                {
                    success = false,
                    message = "Quotation not found, not yours, or not waiting for farmer confirmation."
                });
            }

            bool updated = UpdateQuotationStatusViaApi(quotationId, "Declined by Farmer");
            if (!updated)
            {
                return Content(HttpStatusCode.InternalServerError, new
                {
                    success = false,
                    message = "Failed to decline quotation via service API."
                });
            }

            return Ok(new
            {
                success = true,
                message = "Quotation declined by farmer successfully! Status updated to 'Declined by Farmer'."
            });
        }
        [HttpGet]
        [Route("request/{requestId}")]
        public IHttpActionResult GetSupplyRequestById(string requestId)
        {
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return BadRequest("Request ID is required.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT RequestID, FarmerID, SupplierID, ItemName, RequestedQty, DeliveryLocation, PreferredDate, Status " +
                               "FROM SupplyRequests WHERE RequestID = @RequestID";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@RequestID", requestId.Trim());
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return Ok(new
                            {
                                RequestID = reader["RequestID"] != DBNull.Value ? reader["RequestID"].ToString() : "",
                                FarmerID = reader["FarmerID"] != DBNull.Value ? reader["FarmerID"].ToString() : "",
                                SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                ItemName = reader["ItemName"] != DBNull.Value ? reader["ItemName"].ToString() : "",
                                RequestedQty = reader["RequestedQty"] != DBNull.Value ? Convert.ToInt32(reader["RequestedQty"]) : 0,
                                DeliveryLocation = reader["DeliveryLocation"] != DBNull.Value ? reader["DeliveryLocation"].ToString() : "",
                                PreferredDate = reader["PreferredDate"] != DBNull.Value ? reader["PreferredDate"].ToString() : "",
                                Status = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : ""
                            });
                        }
                    }
                }
            }

            return NotFound();
        }
    }
}