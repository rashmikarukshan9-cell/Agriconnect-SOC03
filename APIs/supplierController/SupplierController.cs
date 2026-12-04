using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using AgriConnect.SupplierrService.Models;
using System.Configuration;
using System.Data.SqlClient;
using BCrypt.Net;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json.Linq; // FIXED: needed for JObject parsing

namespace AgriConnect.SupplierrService.Controllers
{
    [RoutePrefix("api/supplier")]
    public class SupplierController : ApiController
    {
        private string connStr = ConfigurationManager.ConnectionStrings["AgriConnectConn"].ConnectionString;

        private static readonly HttpClient _httpClient = new HttpClient
        {
            BaseAddress = new Uri(ConfigurationManager.AppSettings["AgriConnectApiBaseUrl"] ?? "http://localhost:56445/")
        };

        // FIXED: separate client for the Farmer service (api/farmer/request/{id} lives there)
        // Add <add key="FarmerApiBaseUrl" value="http://localhost:YOUR_FARMER_PORT/" /> in Web.config
        private static readonly HttpClient _farmerClient = new HttpClient
        {
            BaseAddress = new Uri(ConfigurationManager.AppSettings["FarmerApiBaseUrl"]
                                  ?? ConfigurationManager.AppSettings["AgriConnectApiBaseUrl"]
                                  ?? "http://localhost:56445/")
        };

        // FIXED: reads directly from the database instead of calling its own API over HTTP
        private (string Location, string Status) GetSupplierRegionFromApi(string supplierId)
        {
            if (string.IsNullOrWhiteSpace(supplierId)) return ("", "");

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand("SELECT Location, Status FROM Suppliers WHERE SupplierID = @SupplierID", conn))
                {
                    cmd.Parameters.AddWithValue("@SupplierID", supplierId.Trim());
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string loc = reader["Location"] != DBNull.Value ? reader["Location"].ToString().Trim() : "";
                            string status = reader["Status"] != DBNull.Value ? reader["Status"].ToString().Trim() : "";
                            return (loc, status);
                        }
                    }
                }
                return ("", "");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetSupplierRegionFromApi failed: " + ex);
                return ("", "");
            }
        }

        // FIXED: reads directly from the database instead of calling its own API over HTTP
        private List<dynamic> GetAcceptedQuotationsFromApi(string supplierId)
        {
            var list = new List<dynamic>();
            if (string.IsNullOrWhiteSpace(supplierId)) return list;

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT QuotationID, SupplierID, RequestID, ProposedPrice, StockQuantity, DeliveryEstimate, Status " +
                    "FROM SupplierQuotations WHERE SupplierID = @SupplierID AND Status = 'Accepted by Farmer'", conn))
                {
                    cmd.Parameters.AddWithValue("@SupplierID", supplierId.Trim());
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new
                            {
                                QuotationID = reader["QuotationID"] != DBNull.Value ? reader["QuotationID"].ToString() : "",
                                SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                RequestID = reader["RequestID"] != DBNull.Value ? reader["RequestID"].ToString() : "",
                                ProposedPrice = reader["ProposedPrice"] != DBNull.Value ? Convert.ToDecimal(reader["ProposedPrice"]) : 0m,
                                StockQuantity = reader["StockQuantity"] != DBNull.Value ? Convert.ToInt32(reader["StockQuantity"]) : 0,
                                DeliveryEstimate = reader["DeliveryEstimate"] != DBNull.Value ? reader["DeliveryEstimate"].ToString() : "",
                                Status = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : ""
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetAcceptedQuotationsFromApi failed: " + ex);
            }

            return list;
        }

        // FIXED: uses the Farmer service client + JObject parsing, and logs errors
        private dynamic GetSupplyRequestByIdFromApi(string requestId)
        {
            if (string.IsNullOrWhiteSpace(requestId)) return null;

            try
            {
                var response = _farmerClient.GetAsync($"api/farmer/request/{requestId}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    System.Diagnostics.Debug.WriteLine("Farmer API returned " + (int)response.StatusCode + " for request " + requestId);
                    return null;
                }

                string json = response.Content.ReadAsStringAsync().Result;
                JObject obj = JObject.Parse(json);
                JToken data = obj["data"];
                if (data == null || data.Type == JTokenType.Null) data = obj;
                return data;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetSupplyRequestByIdFromApi failed: " + ex);
                return null;
            }
        }

        [HttpGet]
        [Route("profile/{supplierId}")]
        public IHttpActionResult GetSupplierProfile(string supplierId)
        {
            if (string.IsNullOrWhiteSpace(supplierId))
            {
                return BadRequest("SupplierID is required.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT SupplierID, SupplierName, CompanyName, Phone, Email, Location, Category, Status FROM Suppliers WHERE SupplierID = @SupplierID";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SupplierID", supplierId.Trim());
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return Ok(new
                            {
                                SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                SupplierName = reader["SupplierName"] != DBNull.Value ? reader["SupplierName"].ToString() : "",
                                CompanyName = reader["CompanyName"] != DBNull.Value ? reader["CompanyName"].ToString() : "",
                                Phone = reader["Phone"] != DBNull.Value ? reader["Phone"].ToString() : "",
                                Email = reader["Email"] != DBNull.Value ? reader["Email"].ToString() : "",
                                Location = reader["Location"] != DBNull.Value ? reader["Location"].ToString() : "",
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
        [Route("accepted-quotations/{supplierId}")]
        public IHttpActionResult GetAcceptedQuotations(string supplierId)
        {
            if (string.IsNullOrWhiteSpace(supplierId))
            {
                return BadRequest("SupplierID is required.");
            }

            var acceptedList = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT QuotationID, SupplierID, RequestID, ProposedPrice, StockQuantity, DeliveryEstimate, Status " +
                               "FROM SupplierQuotations WHERE SupplierID = @SupplierID AND Status = 'Accepted by Farmer'";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SupplierID", supplierId.Trim());
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            acceptedList.Add(new
                            {
                                QuotationID = reader["QuotationID"] != DBNull.Value ? reader["QuotationID"].ToString() : "",
                                SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                RequestID = reader["RequestID"] != DBNull.Value ? reader["RequestID"].ToString() : "",
                                ProposedPrice = reader["ProposedPrice"] != DBNull.Value ? Convert.ToDecimal(reader["ProposedPrice"]) : 0m,
                                StockQuantity = reader["StockQuantity"] != DBNull.Value ? Convert.ToInt32(reader["StockQuantity"]) : 0,
                                DeliveryEstimate = reader["DeliveryEstimate"] != DBNull.Value ? reader["DeliveryEstimate"].ToString() : "",
                                Status = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : ""
                            });
                        }
                    }
                }
            }

            return Ok(new { success = true, data = acceptedList });
        }

        // 1. Get Supplies
        [HttpGet]
        [Route("supplies")]
        public IHttpActionResult GetSupplies()
        {
            var suppliersList = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT SupplierID, CompanyName, Email, Phone, Location, Category, Status FROM Suppliers";
                SqlCommand cmd = new SqlCommand(query, conn);

                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    suppliersList.Add(new
                    {
                        SupplierID = reader["SupplierID"].ToString(),
                        CompanyName = reader["CompanyName"].ToString(),
                        Email = reader["Email"].ToString(),
                        Phone = reader["Phone"].ToString(),
                        Location = reader["Location"] != DBNull.Value ? reader["Location"].ToString() : "",
                        Category = reader["Category"] != DBNull.Value ? reader["Category"].ToString() : "",
                        Status = reader["Status"].ToString()
                    });
                }
            }

            return Ok(suppliersList);
        }

        // 2. Get Requests for Specific Supplier
        [HttpGet]
        [Route("requests/{supplierId}")]
        public IHttpActionResult GetRequestsForSupplier(string supplierId)
        {
            var requests = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT RequestID, FarmerID, SupplierID, ItemName, RequestedQty, DeliveryLocation, PreferredDate, Status " +
                               "FROM SupplyRequests WHERE SupplierID = @SupplierID OR SupplierID IS NULL";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SupplierID", supplierId);
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            requests.Add(new
                            {
                                RequestID = reader["RequestID"].ToString(),
                                FarmerID = reader["FarmerID"].ToString(),
                                SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                IsOpenRequest = reader["SupplierID"] == DBNull.Value,
                                ItemName = reader["ItemName"].ToString(),
                                Quantity = Convert.ToInt32(reader["RequestedQty"]),
                                Location = reader["DeliveryLocation"] != DBNull.Value ? reader["DeliveryLocation"].ToString() : "",
                                PreferredDate = reader["PreferredDate"] != DBNull.Value ? Convert.ToDateTime(reader["PreferredDate"]).ToString("yyyy-MM-dd") : "",
                                Status = reader["Status"].ToString()
                            });
                        }
                    }
                }
            }

            return Ok(new { success = true, data = requests });
        }

        // 3. Register Supplier
        [HttpPost]
        [Route("register")]
        public IHttpActionResult RegisterSupplier([FromBody] Supplier supplier)
        {
            if (supplier == null || !ModelState.IsValid)
            {
                return BadRequest("Invalid supplier data.");
            }

            if (string.IsNullOrEmpty(supplier.SupplierID))
            {
                supplier.SupplierID = "SUP-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper();
            }

            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(supplier.Password);
            string finalCompanyName = !string.IsNullOrWhiteSpace(supplier.CompanyName)
    ? supplier.CompanyName.Trim()
    : supplier.SupplierName?.Trim();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "INSERT INTO Suppliers (SupplierID, CompanyName, Phone, Password, Email, Location, Category, Status) " +
                               "VALUES (@SupplierID, @CompanyName, @Phone, @Password, @Email, @Location, @Category, 'Active')";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@SupplierID", supplier.SupplierID);
              
                cmd.Parameters.AddWithValue("@CompanyName", supplier.CompanyName ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Phone", supplier.Phone ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Password", hashedPassword);
                cmd.Parameters.AddWithValue("@Email", supplier.Email ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Location", supplier.Location ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Category", supplier.Category ?? (object)DBNull.Value);

                conn.Open();
                string checkEmailQuery = "SELECT COUNT(1) FROM Suppliers WHERE Email = @Email";
                using (SqlCommand checkCmd = new SqlCommand(checkEmailQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@Email", supplier.Email);
                    if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                    {
                        return Content(HttpStatusCode.Conflict, new { success = false, message = "This email is already registered as a Supplier." });
                    }
                }
                cmd.ExecuteNonQuery();
            }

            supplier.Password = null;
            return Ok(new
            {
                success = true,
                message = "Supplier registered successfully with hashed password, location and category!",
                data = supplier
            });
        }

        // 4. Supplier Login
        [HttpPost]
        [Route("login")]
        public IHttpActionResult SupplierLogin([FromBody] SupplierLoginModel credentials)
        {
            if (credentials == null || string.IsNullOrEmpty(credentials.Email) || string.IsNullOrEmpty(credentials.Password))
            {
                return BadRequest("Email and Password are required.");
            }

            bool isValidSupplier = false;
            string dbHashedPassword = string.Empty;
            string dbStatus = string.Empty;
            string dbSupplierId = string.Empty;
            string dbSupplierName = string.Empty;
            bool userExists = false;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT SupplierID,CompanyName, Password, Status FROM Suppliers WHERE Email = @Email";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Email", credentials.Email);

                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        dbSupplierId = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : string.Empty;
                        string companyName = reader["CompanyName"] != DBNull.Value ? reader["CompanyName"].ToString() : string.Empty;

                        dbSupplierName = !string.IsNullOrWhiteSpace(companyName) ? companyName : dbSupplierId;
                        dbHashedPassword = reader["Password"] != DBNull.Value ? reader["Password"].ToString() : string.Empty;
                        dbStatus = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : "Active";
                        userExists = true;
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
                    isValidSupplier = true;
                }
            }

            if (isValidSupplier)
            {
                return Ok(new
                {
                    success = true,
                    message = "Supplier login successful!",
                    role = "Supplier",
                    supplierId = dbSupplierId,
                    supplierName = dbSupplierName,

                    token = "supplier-secure-token-xyz"
                });
            }

            return Content(HttpStatusCode.Unauthorized, new { success = false, message = "Invalid supplier credentials." });
        }

        [HttpPost]
        [Route("submit-quotation")]
        public IHttpActionResult SubmitQuotation([FromBody] SupplierQuotation quotation)
        {
            if (quotation == null || string.IsNullOrEmpty(quotation.SupplierID) || string.IsNullOrEmpty(quotation.RequestID))
            {
                return BadRequest("SupplierID and RequestID are required.");
            }

            if (quotation.ProposedPrice <= 0)
            {
                return BadRequest("Proposed price must be greater than 0.");
            }

            if (string.IsNullOrEmpty(quotation.QuotationID))
            {
                quotation.QuotationID = "Q-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper();
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string checkReqQuery = "SELECT SupplierID FROM SupplyRequests WHERE RequestID = @RequestID";
                using (SqlCommand checkReqCmd = new SqlCommand(checkReqQuery, conn))
                {
                    checkReqCmd.Parameters.AddWithValue("@RequestID", quotation.RequestID);

                    object assignedSupObj = checkReqCmd.ExecuteScalar();
                    if (assignedSupObj == null)
                    {
                        return Content(HttpStatusCode.NotFound, new
                        {
                            success = false,
                            message = "Supply request not found."
                        });
                    }

                    string assignedSupplierId = assignedSupObj != DBNull.Value ? assignedSupObj.ToString() : null;
                    if (!string.IsNullOrEmpty(assignedSupplierId) && assignedSupplierId != quotation.SupplierID)
                    {
                        return Content(HttpStatusCode.Forbidden, new
                        {
                            success = false,
                            message = "This supply request is assigned to another supplier."
                        });
                    }
                }

                string checkStatusQuery = "SELECT Status FROM SupplyRequests WHERE RequestID = @RequestID";
                using (SqlCommand checkStatusCmd = new SqlCommand(checkStatusQuery, conn))
                {
                    checkStatusCmd.Parameters.AddWithValue("@RequestID", quotation.RequestID);

                    object reqStatusObj = checkStatusCmd.ExecuteScalar();
                    string reqStatus = reqStatusObj != null && reqStatusObj != DBNull.Value
                        ? reqStatusObj.ToString().Trim()
                        : string.Empty;

                    if (!string.Equals(reqStatus, "Approved by Officer", StringComparison.OrdinalIgnoreCase))
                    {
                        return Content(HttpStatusCode.BadRequest, new
                        {
                            success = false,
                            message = $"Quotations can only be submitted for requests with status 'Approved by Officer' (Current status: '{reqStatus}')."
                        });
                    }
                }

                string dupQuery = "SELECT COUNT(1) FROM SupplierQuotations WHERE RequestID = @RequestID AND SupplierID = @SupplierID";
                using (SqlCommand dupCmd = new SqlCommand(dupQuery, conn))
                {
                    dupCmd.Parameters.AddWithValue("@RequestID", quotation.RequestID);
                    dupCmd.Parameters.AddWithValue("@SupplierID", quotation.SupplierID);

                    int alreadyQuoted = Convert.ToInt32(dupCmd.ExecuteScalar());
                    if (alreadyQuoted > 0)
                    {
                        return Content(HttpStatusCode.Conflict, new
                        {
                            success = false,
                            message = "You have already submitted a quotation for this supply request."
                        });
                    }
                }

                string insertQuery = "INSERT INTO SupplierQuotations (QuotationID, SupplierID, RequestID, ProposedPrice, StockQuantity, DeliveryEstimate, Status) " +
                                     "VALUES (@QuotationID, @SupplierID, @RequestID, @ProposedPrice, @StockQuantity, @DeliveryEstimate, 'Pending Officer Approval')";

                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@QuotationID", quotation.QuotationID);
                    cmd.Parameters.AddWithValue("@SupplierID", quotation.SupplierID);
                    cmd.Parameters.AddWithValue("@RequestID", quotation.RequestID);
                    cmd.Parameters.AddWithValue("@ProposedPrice", quotation.ProposedPrice);
                    cmd.Parameters.AddWithValue("@StockQuantity", quotation.StockQuantity);
                    cmd.Parameters.AddWithValue("@DeliveryEstimate", (object)quotation.DeliveryEstimate ?? DBNull.Value);

                    cmd.ExecuteNonQuery();
                }

                string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                {
                    logCmd.Parameters.AddWithValue("@UserID", quotation.SupplierID);
                    logCmd.Parameters.AddWithValue("@Action", "SUBMIT_QUOTATION");
                    logCmd.Parameters.AddWithValue("@Description", $"Supplier submitted quotation {quotation.QuotationID} for request {quotation.RequestID}.");
                    logCmd.ExecuteNonQuery();
                }
            }

            return Ok(new
            {
                success = true,
                message = "Quotation submitted successfully!",
                data = quotation
            });
        }

        // 6. Get All Quotations and Statuses for a Specific Supplier
        [HttpGet]
        [Route("quotations/{supplierId}")]
        public IHttpActionResult GetQuotationsForSupplier(string supplierId)
        {
            var supplierQuotations = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT QuotationID, SupplierID, RequestID, ProposedPrice, StockQuantity, DeliveryEstimate, Status " +
                               "FROM SupplierQuotations WHERE SupplierID = @SupplierID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SupplierID", supplierId);
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            supplierQuotations.Add(new
                            {
                                QuotationID = reader["QuotationID"].ToString(),
                                SupplierID = reader["SupplierID"].ToString(),
                                RequestID = reader["RequestID"].ToString(),
                                ProposedPrice = Convert.ToDecimal(reader["ProposedPrice"]),
                                StockQuantity = reader["StockQuantity"] != DBNull.Value ? Convert.ToInt32(reader["StockQuantity"]) : 0,
                                DeliveryEstimate = reader["DeliveryEstimate"] != DBNull.Value ? reader["DeliveryEstimate"].ToString() : "",
                                Status = reader["Status"].ToString()
                            });
                        }
                    }
                }
            }

            return Ok(new
            {
                success = true,
                message = "Retrieved quotations for the supplier successfully.",
                data = supplierQuotations
            });
        }

        // 7. Get Inventory for a Specific Supplier (Updated with correct DB columns)
        [HttpGet]
        [Route("inventory/{supplierId}")]
        public IHttpActionResult GetInventoryForSupplier(string supplierId)
        {
            var inventoryList = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT SupplyID, SupplierID, ItemName, Quantity, Unit, Price " +
                               "FROM SupplierInventory WHERE SupplierID = @SupplierID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SupplierID", supplierId);
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            inventoryList.Add(new
                            {
                                SupplyID = reader["SupplyID"].ToString(),
                                SupplierID = reader["SupplierID"].ToString(),
                                ItemName = reader["ItemName"].ToString(),
                                Quantity = reader["Quantity"] != DBNull.Value ? Convert.ToInt32(reader["Quantity"]) : 0,
                                Unit = reader["Unit"] != DBNull.Value ? reader["Unit"].ToString() : "",
                                Price = reader["Price"] != DBNull.Value ? Convert.ToDecimal(reader["Price"]) : 0
                            });
                        }
                    }
                }
            }

            return Ok(new
            {
                success = true,
                message = "Retrieved inventory successfully.",
                data = inventoryList
            });
        }

        // 8. Add Item to Supplier Inventory (Updated with correct DB columns)
        [HttpPost]
        [Route("inventory/add")]
        public IHttpActionResult AddInventoryItem([FromBody] SupplierInventory inventory)
        {
            if (inventory == null || string.IsNullOrWhiteSpace(inventory.SupplierID) || string.IsNullOrWhiteSpace(inventory.ItemName))
            {
                return BadRequest("SupplierID and ItemName are required.");
            }

            if (string.IsNullOrEmpty(inventory.SupplyID))
            {
                inventory.SupplyID = "SUPP-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper();
            }

            string rawUnit = string.IsNullOrWhiteSpace(inventory.Unit) ? "Kg" : inventory.Unit.Trim();
            string normalizedUnit;
            switch (rawUnit.ToLowerInvariant())
            {
                case "kg":
                case "kgs":
                    normalizedUnit = "Kg";
                    break;
                case "ton":
                case "tons":
                    normalizedUnit = "Tons";
                    break;
                case "bag":
                case "bags":
                    normalizedUnit = "Bags";
                    break;
                case "liter":
                case "liters":
                case "l":
                    normalizedUnit = "Liters";
                    break;
                case "packet":
                case "packets":
                    normalizedUnit = "Packets";
                    break;
                default:
                    normalizedUnit = char.ToUpperInvariant(rawUnit[0]) + rawUnit.Substring(1);
                    break;
            }

            inventory.Unit = normalizedUnit;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "INSERT INTO SupplierInventory (SupplyID, SupplierID, ItemName, Quantity, Unit, Price) " +
                               "VALUES (@SupplyID, @SupplierID, @ItemName, @Quantity, @Unit, @Price)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SupplyID", inventory.SupplyID);
                    cmd.Parameters.AddWithValue("@SupplierID", inventory.SupplierID.Trim());
                    cmd.Parameters.AddWithValue("@ItemName", inventory.ItemName.Trim());
                    cmd.Parameters.AddWithValue("@Quantity", inventory.Quantity);
                    cmd.Parameters.AddWithValue("@Unit", normalizedUnit);
                    cmd.Parameters.AddWithValue("@Price", inventory.Price);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }

            return Ok(new
            {
                success = true,
                message = "Inventory item added successfully!",
                data = inventory
            });
        }

        // 8b. Update Supplier Inventory Item
        [HttpPut]
        [Route("inventory/update/{supplyId}")]
        public IHttpActionResult UpdateInventoryItem(string supplyId, [FromBody] SupplierInventory inventory)
        {
            if (string.IsNullOrWhiteSpace(supplyId) || inventory == null)
            {
                return BadRequest("SupplyID and inventory data are required.");
            }

            if (string.IsNullOrWhiteSpace(inventory.SupplierID))
            {
                return BadRequest("SupplierID is required.");
            }

            string rawUnit = string.IsNullOrWhiteSpace(inventory.Unit) ? "Kg" : inventory.Unit.Trim();
            string normalizedUnit;
            switch (rawUnit.ToLowerInvariant())
            {
                case "kg":
                case "kgs":
                    normalizedUnit = "Kg";
                    break;
                case "ton":
                case "tons":
                    normalizedUnit = "Tons";
                    break;
                case "bag":
                case "bags":
                    normalizedUnit = "Bags";
                    break;
                case "liter":
                case "liters":
                case "l":
                    normalizedUnit = "Liters";
                    break;
                case "packet":
                case "packets":
                    normalizedUnit = "Packets";
                    break;
                default:
                    normalizedUnit = char.ToUpperInvariant(rawUnit[0]) + rawUnit.Substring(1);
                    break;
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"
                    UPDATE SupplierInventory
                    SET Quantity = @Quantity,
                        Unit = @Unit,
                        Price = @Price
                    WHERE SupplyID = @SupplyID AND SupplierID = @SupplierID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SupplyID", supplyId.Trim());
                    cmd.Parameters.AddWithValue("@SupplierID", inventory.SupplierID.Trim());
                    cmd.Parameters.AddWithValue("@Quantity", inventory.Quantity);
                    cmd.Parameters.AddWithValue("@Unit", normalizedUnit);
                    cmd.Parameters.AddWithValue("@Price", inventory.Price);

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected == 0)
                    {
                        return Content(HttpStatusCode.NotFound, new
                        {
                            success = false,
                            message = "Inventory item not found for this supplier."
                        });
                    }
                }
            }

            inventory.SupplyID = supplyId.Trim();
            inventory.Unit = normalizedUnit;

            return Ok(new
            {
                success = true,
                message = "Inventory item updated successfully!",
                data = inventory
            });
        }

        // 8c. Delete Supplier Inventory Item
        [HttpDelete]
        [Route("inventory/delete/{supplyId}")]
        public IHttpActionResult DeleteInventoryItem(string supplyId, string supplierId = null)
        {
            if (string.IsNullOrWhiteSpace(supplyId))
            {
                return BadRequest("SupplyID is required.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = string.IsNullOrWhiteSpace(supplierId)
                    ? "DELETE FROM SupplierInventory WHERE SupplyID = @SupplyID"
                    : "DELETE FROM SupplierInventory WHERE SupplyID = @SupplyID AND SupplierID = @SupplierID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SupplyID", supplyId.Trim());
                    if (!string.IsNullOrWhiteSpace(supplierId))
                    {
                        cmd.Parameters.AddWithValue("@SupplierID", supplierId.Trim());
                    }

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected == 0)
                    {
                        return Content(HttpStatusCode.NotFound, new
                        {
                            success = false,
                            message = "Inventory item not found."
                        });
                    }
                }
            }

            return Ok(new
            {
                success = true,
                message = "Inventory item deleted successfully!"
            });
        }

        // 9. Get Confirmed Orders / Deliveries for Supplier Dashboard (NO SQL INNER JOIN -> Via APIs)
        [HttpGet]
        [Route("deliveries/{supplierId}")]
        public IHttpActionResult GetConfirmedDeliveries(string supplierId)
        {
            var deliveries = new List<object>();
            var acceptedQuotations = GetAcceptedQuotationsFromApi(supplierId);

            foreach (var q in acceptedQuotations)
            {
                string reqId = q?.RequestID != null ? (string)q.RequestID : "";
                string quotId = q?.QuotationID != null ? (string)q.QuotationID : "";
                if (string.IsNullOrWhiteSpace(reqId)) continue;

                dynamic req = GetSupplyRequestByIdFromApi(reqId);
                if (req == null) continue;

                // FIXED: Quantity / Location fall back to RequestedQty / DeliveryLocation
                // in case the Farmer API returns the raw DB column names
                deliveries.Add(new
                {
                    RequestID = reqId,
                    QuotationID = quotId,
                    FarmerID = req?.FarmerID != null ? (string)req.FarmerID : "",
                    ItemName = req?.ItemName != null ? (string)req.ItemName : "",
                    Quantity = req?.Quantity != null ? Convert.ToInt32(req.Quantity)
                             : (req?.RequestedQty != null ? Convert.ToInt32(req.RequestedQty) : 0),
                    Location = req?.Location != null ? (string)req.Location
                             : (req?.DeliveryLocation != null ? (string)req.DeliveryLocation : ""),
                    PreferredDate = req?.PreferredDate != null ? (string)req.PreferredDate : "",
                    Status = req?.Status != null ? (string)req.Status : ""
                });
            }

            return Ok(new { success = true, data = deliveries });
        }

        // 10. Update Delivery Status (Order Confirmed -> Dispatched -> Delivered) (NO SQL INNER JOIN -> Via APIs)
        [HttpPut]
        [Route("delivery-status/{requestId}/{supplierId}")]
        public IHttpActionResult UpdateDeliveryStatus(string requestId, string supplierId, [FromBody] DeliveryStatusRequest body)
        {
            if (body == null || string.IsNullOrWhiteSpace(body.DeliveryStatus))
            {
                return BadRequest("DeliveryStatus is required (e.g., 'Dispatched', 'Delivered').");
            }

            string newStatus = body.DeliveryStatus.Trim();
            if (newStatus != "Dispatched" && newStatus != "In Transit" && newStatus != "Delivered")
            {
                return BadRequest("Invalid status. Allowed values: Dispatched, In Transit, Delivered.");
            }

            var acceptedQuotations = GetAcceptedQuotationsFromApi(supplierId);
            bool hasAcceptedQuotationForRequest = acceptedQuotations.Any(q =>
                string.Equals(q?.RequestID != null ? (string)q.RequestID : "", requestId, StringComparison.OrdinalIgnoreCase));

            if (!hasAcceptedQuotationForRequest)
            {
                return Content(HttpStatusCode.Forbidden, new
                {
                    success = false,
                    message = "Confirmed order not found for this supplier."
                });
            }

            dynamic req = GetSupplyRequestByIdFromApi(requestId);
            if (req == null)
            {
                return Content(HttpStatusCode.Forbidden, new
                {
                    success = false,
                    message = "Confirmed order not found for this supplier."
                });
            }

            string currentStatus = req?.Status != null ? (string)req.Status : "";
            if (currentStatus != "Order Confirmed" && currentStatus != "Dispatched" && currentStatus != "In Transit")
            {
                return BadRequest($"Cannot update delivery status from current status '{currentStatus}'.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string updateQuery = "UPDATE SupplyRequests SET Status = @Status WHERE RequestID = @RequestID";
                using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                {
                    updateCmd.Parameters.AddWithValue("@Status", newStatus);
                    updateCmd.Parameters.AddWithValue("@RequestID", requestId);
                    updateCmd.ExecuteNonQuery();
                }

                string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                {
                    logCmd.Parameters.AddWithValue("@UserID", supplierId);
                    logCmd.Parameters.AddWithValue("@Action", "UPDATE_DELIVERY_STATUS");
                    logCmd.Parameters.AddWithValue("@Description", $"Supplier {supplierId} updated delivery status of request {requestId} to '{newStatus}'.");
                    logCmd.ExecuteNonQuery();
                }
            }

            return Ok(new
            {
                success = true,
                message = $"Delivery status updated to '{newStatus}' successfully!",
                requestId = requestId,
                status = newStatus
            });
        }

        // 11. Get Regional Supply Request Notifications for a Specific Supplier (NO SQL INNER JOIN -> Via API)
        [HttpGet]
        [Route("notifications/{supplierId}")]
        public IHttpActionResult GetRegionalNotifications(string supplierId)
        {
            if (string.IsNullOrWhiteSpace(supplierId))
            {
                return BadRequest("SupplierID is required.");
            }

            var supplierInfo = GetSupplierRegionFromApi(supplierId);
            if (!string.Equals(supplierInfo.Status, "Active", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(supplierInfo.Location))
            {
                return Ok(new { success = true, data = new List<object>() });
            }

            string normalizedSupplierLoc = supplierInfo.Location.Trim().ToLowerInvariant();
            var notifications = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"
                    SELECT RequestID, FarmerID, ItemName, RequestedQty,
                           DeliveryLocation, PreferredDate, Status, NotifiedAt
                    FROM SupplyRequests
                    WHERE SupplierID IS NULL
                      AND IsNotified = 1
                      AND DeliveryLocation IS NOT NULL
                    ORDER BY NotifiedAt DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string loc = reader["DeliveryLocation"] != DBNull.Value ? reader["DeliveryLocation"].ToString().Trim() : "";
                            if (loc.ToLowerInvariant() != normalizedSupplierLoc)
                            {
                                continue;
                            }

                            string reqId = reader["RequestID"].ToString();
                            string item = reader["ItemName"].ToString();
                            int qty = Convert.ToInt32(reader["RequestedQty"]);

                            notifications.Add(new
                            {
                                RequestID = reqId,
                                FarmerID = reader["FarmerID"].ToString(),
                                ItemName = item,
                                Quantity = qty,
                                Location = loc,
                                PreferredDate = reader["PreferredDate"] != DBNull.Value ? Convert.ToDateTime(reader["PreferredDate"]).ToString("yyyy-MM-dd") : "",
                                Status = reader["Status"].ToString(),
                                NotifiedAt = reader["NotifiedAt"] != DBNull.Value ? Convert.ToDateTime(reader["NotifiedAt"]).ToString("yyyy-MM-dd HH:mm") : "",
                                Message = $"New regional supply request {reqId}: {item} (Qty: {qty}) needed in {loc}."
                            });
                        }
                    }
                }
            }

            return Ok(new { success = true, data = notifications });
        }
        // 12. Get Quotations by RequestID (Called by FarmerController via API)
        [HttpGet]
        [Route("quotations-by-request/{requestId}")]
        public IHttpActionResult GetQuotationsByRequest(string requestId)
        {
            if (string.IsNullOrWhiteSpace(requestId))
            {
                return BadRequest("RequestID is required.");
            }

            var list = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT QuotationID, SupplierID, RequestID, ProposedPrice, StockQuantity, DeliveryEstimate, Status " +
                               "FROM SupplierQuotations WHERE RequestID = @RequestID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@RequestID", requestId.Trim());
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new
                            {
                                QuotationID = reader["QuotationID"] != DBNull.Value ? reader["QuotationID"].ToString() : "",
                                SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                RequestID = reader["RequestID"] != DBNull.Value ? reader["RequestID"].ToString() : "",
                                ProposedPrice = reader["ProposedPrice"] != DBNull.Value ? Convert.ToDecimal(reader["ProposedPrice"]) : 0m,
                                StockQuantity = reader["StockQuantity"] != DBNull.Value ? Convert.ToInt32(reader["StockQuantity"]) : 0,
                                DeliveryEstimate = reader["DeliveryEstimate"] != DBNull.Value ? reader["DeliveryEstimate"].ToString() : "",
                                Status = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : ""
                            });
                        }
                    }
                }
            }

            return Ok(new { success = true, data = list });
        }

        // 13. Get Single Quotation by QuotationID (Called by FarmerController via API)
        [HttpGet]
        [Route("quotation/{quotationId}")]
        public IHttpActionResult GetQuotationById(string quotationId)
        {
            if (string.IsNullOrWhiteSpace(quotationId))
            {
                return BadRequest("QuotationID is required.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT QuotationID, SupplierID, RequestID, ProposedPrice, StockQuantity, DeliveryEstimate, Status " +
                               "FROM SupplierQuotations WHERE QuotationID = @QuotationID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@QuotationID", quotationId.Trim());
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return Ok(new
                            {
                                success = true,
                                data = new
                                {
                                    QuotationID = reader["QuotationID"] != DBNull.Value ? reader["QuotationID"].ToString() : "",
                                    SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                    RequestID = reader["RequestID"] != DBNull.Value ? reader["RequestID"].ToString() : "",
                                    ProposedPrice = reader["ProposedPrice"] != DBNull.Value ? Convert.ToDecimal(reader["ProposedPrice"]) : 0m,
                                    StockQuantity = reader["StockQuantity"] != DBNull.Value ? Convert.ToInt32(reader["StockQuantity"]) : 0,
                                    DeliveryEstimate = reader["DeliveryEstimate"] != DBNull.Value ? reader["DeliveryEstimate"].ToString() : "",
                                    Status = reader["Status"] != DBNull.Value ? reader["Status"].ToString() : ""
                                }
                            });
                        }
                    }
                }
            }

            return NotFound();
        }

        // 14. Update Quotation Status (Called by FarmerController via API)
        [HttpPut]
        [Route("quotation-status/{quotationId}")]
        public IHttpActionResult UpdateQuotationStatus(string quotationId, [FromBody] string newStatus)
        {
            if (string.IsNullOrWhiteSpace(quotationId) || string.IsNullOrWhiteSpace(newStatus))
            {
                return BadRequest("QuotationID and new status are required.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "UPDATE SupplierQuotations SET Status = @Status WHERE QuotationID = @QuotationID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Status", newStatus.Trim());
                    cmd.Parameters.AddWithValue("@QuotationID", quotationId.Trim());

                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        return NotFound();
                    }
                }
            }

            return Ok(new
            {
                success = true,
                message = "Quotation status updated successfully."
            });
        }
    }

}