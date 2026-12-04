using AgriConnect.AdminService1.Models;
using BCrypt.Net;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Configuration; 
using System.Data.SqlClient;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Web.Http;
using AgriConnect.Common;

namespace AgriConnect.AdminService1.Controllers
{
    [RoutePrefix("api/admin")]
    public class AdminController : ApiController
    {
        private string connStr = ConfigurationManager.ConnectionStrings["AgriConnectConn"].ConnectionString;
        [HttpPost]
        [Route("login")]
        public IHttpActionResult AdminLogin([FromBody] AdminLoginModel credentials)
        {
            if (credentials == null || string.IsNullOrEmpty(credentials.Username) || string.IsNullOrEmpty(credentials.Password))
            {
                return BadRequest("Username and Password are required.");
            }

            string dbHashedPassword = string.Empty;
            bool userExists = false;

            // 1.  Username  Hashed Password 
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT Password FROM Admins WHERE Username = @Username";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Username", credentials.Username);
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            dbHashedPassword = reader["Password"].ToString();
                            userExists = true;
                        }
                    }
                }
            }

            if (!userExists)
            {
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = "Invalid admin credentials." });
            }

            
            // 2. BCrypt(Verify)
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
                // JWT Token 
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(ConfigurationManager.AppSettings["JwtSecret"]);
                var tokenDescriptor = new SecurityTokenDescriptor
                {
                    Subject = new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.Name, credentials.Username),
                        new Claim(ClaimTypes.Role, "Admin")
                    }),
                    Expires = DateTime.UtcNow.AddHours(3),
                    Issuer = ConfigurationManager.AppSettings["JwtIssuer"],
                    Audience = ConfigurationManager.AppSettings["JwtAudience"],
                    SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
                };
                var token = tokenHandler.CreateToken(tokenDescriptor);
                var tokenString = tokenHandler.WriteToken(token);

                return Ok(new
                {
                    success = true,
                    message = "Admin login successful!",
                    role = "Admin",
                    token = tokenString
                });
            }

            return Content(HttpStatusCode.Unauthorized, new { success = false, message = "Invalid admin credentials." });
        }

        // 2. Get System Stats
        [HttpGet]
        [Route("system-stats")]
        public IHttpActionResult GetSystemStats()
        {
            int farmerCount = 0;
            int supplierCount = 0;
            int officerCount = 0;
            int pendingReqCount = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                SqlCommand cmd1 = new SqlCommand("SELECT COUNT(*) FROM Farmers", conn);
                farmerCount = (int)cmd1.ExecuteScalar();

                SqlCommand cmd2 = new SqlCommand("SELECT COUNT(*) FROM Suppliers", conn);
                supplierCount = (int)cmd2.ExecuteScalar();

                SqlCommand cmd3 = new SqlCommand("SELECT COUNT(*) FROM Officers", conn);
                officerCount = (int)cmd3.ExecuteScalar();

                SqlCommand cmd4 = new SqlCommand("SELECT COUNT(*) FROM SupplyRequests WHERE Status = 'Pending'", conn);
                pendingReqCount = (int)cmd4.ExecuteScalar();
            }

            var stats = new SystemStats
            {
                TotalFarmers = farmerCount,
                TotalSuppliers = supplierCount,
                TotalOfficers = officerCount,
                PendingRequests = pendingReqCount
            };

            return Ok(stats);
        }

        // 3. Get All Users (Farmers, Suppliers and Officers Database )
        [HttpGet]
        [Route("users")]
        public IHttpActionResult GetAllUsers()
        {
            var userList = new List<SystemUser>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                // Farmers, Suppliers and Officers data query 
                string query = "SELECT FarmerID AS UserID, FullName AS Name, 'Farmer' AS Role, Status FROM Farmers " +
                               "UNION " +
                               "SELECT SupplierID AS UserID, CompanyName AS Name, 'Supplier' AS Role, Status FROM Suppliers " +
                               "UNION " +
                               "SELECT OfficerID AS UserID,FullName AS Name, 'Officer' AS Role, Status FROM Officers";

                SqlCommand cmd = new SqlCommand(query, conn);
                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    userList.Add(new SystemUser
                    {
                        UserID = reader["UserID"].ToString(),
                        Name = reader["Name"].ToString(),
                        Role = reader["Role"].ToString(),
                        Status = reader["Status"].ToString()
                    });
                }
            }

            return Ok(userList);
        }

        // 4. Update User Status (Farmers, Suppliers  Officers Status Update)
        [HttpPut]
        [Route("update-status/{userId}")]
        public IHttpActionResult UpdateUserStatus(string userId, [FromBody] string newStatus)
        {
            // Token  (Admin Authorization)
            string errorMsg;
            if (!ValidateAdminToken(out errorMsg))
            {
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = errorMsg });
            }
            string[] allowedStatuses = { "Active", "Suspended", "Inactive" };
            if (string.IsNullOrWhiteSpace(newStatus) || !allowedStatuses.Contains(newStatus))
            {
                return BadRequest("Invalid status. Allowed values are: Active, Suspended, Inactive.");
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "";
                if (userId.StartsWith("F"))
                {
                    query = "UPDATE Farmers SET Status = @Status WHERE FarmerID = @UserID";
                }
                else if (userId.StartsWith("S"))
                {
                    query = "UPDATE Suppliers SET Status = @Status WHERE SupplierID = @UserID";
                }
                else if (userId.StartsWith("O"))
                {
                    query = "UPDATE Officers SET Status = @Status WHERE OfficerID = @UserID";
                }
                else
                {
                    return BadRequest("Invalid User ID format.");
                }

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Status", newStatus);
                cmd.Parameters.AddWithValue("@UserID", (object)userId ?? DBNull.Value);

                conn.Open();
                int rowsAffected = cmd.ExecuteNonQuery(); // Row count

                // User ID  database  NotFound 
                if (rowsAffected == 0)
                {
                    return NotFound();
                }
            }

            return Ok(new
            {
                success = true,
                message = $"User ID {userId} status has been successfully updated to '{newStatus}' in database!"
            });
        }

        // 5. Delete User (Farmers, Suppliers or Officers Database)
        [HttpDelete]
        [Route("delete-user/{userId}")]
        public IHttpActionResult DeleteUser(string userId)
        {
            // Token (Admin Authorization)
            string errorMsg;
            if (!ValidateAdminToken(out errorMsg))
            {
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = errorMsg });
            }

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "";
                if (userId.StartsWith("F"))
                {
                    query = "DELETE FROM Farmers WHERE FarmerID = @UserID";
                }
                else if (userId.StartsWith("S"))
                {
                    query = "DELETE FROM Suppliers WHERE SupplierID = @UserID";
                }
                else if (userId.StartsWith("O"))
                {
                    query = "DELETE FROM Officers WHERE OfficerID = @UserID";
                }
                else
                {
                    return BadRequest("Invalid User ID format.");
                }

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@UserID", userId);

                conn.Open();
                int rowsAffected = cmd.ExecuteNonQuery(); // Row count 

                // User ID  database  NotFound 
                if (rowsAffected == 0)
                {
                    return NotFound();
                }
            }

            return Ok(new
            {
                success = true,
                message = $"User ID {userId} has been successfully deleted from database!"
            });
        }

        // ==========================================
        // 6. SYSTEM LOGS & MONITORING
        // ==========================================

        [HttpGet]
        [Route("logs")]
        public IHttpActionResult GetSystemLogs()
        {
            // Token  (Admin Authorization)
            string errorMsg;
            if (!ValidateAdminToken(out errorMsg))
            {
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = errorMsg });
            }

            var logsList = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT LogID, UserID, Action, Description, Timestamp FROM SystemLogs ORDER BY Timestamp DESC";
                SqlCommand cmd = new SqlCommand(query, conn);

                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    logsList.Add(new
                    {
                        LogID = reader["LogID"].ToString(),
                        UserID = reader["UserID"].ToString(),
                        Action = reader["Action"].ToString(),
                        Description = reader["Description"].ToString(),
                        Timestamp = Convert.ToDateTime(reader["Timestamp"]).ToString("yyyy-MM-dd HH:mm:ss")
                    });
                }
            }

            return Ok(new
            {
                success = true,
                message = "System logs retrieved successfully for monitoring.",
                data = logsList
            });
        }

        // 7. Get All Supplier Inventory Items for Admin Monitoring
        [HttpGet]
        [Route("supplier-inventory")]
        public IHttpActionResult GetAllSupplierInventory()
        {
            string errorMsg;
            if (!ValidateAdminToken(out errorMsg))
            {
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = errorMsg });
            }

            var inventoryList = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT i.SupplyID, i.SupplierID, s.CompanyName, i.ItemName, i.Quantity, i.Unit, i.Price " +
                               "FROM SupplierInventory i " +
                               "LEFT JOIN Suppliers s ON i.SupplierID = s.SupplierID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            inventoryList.Add(new
                            {
                                SupplyID = reader["SupplyID"].ToString(),
                                SupplierID = reader["SupplierID"].ToString(),
                                CompanyName = reader["CompanyName"] != DBNull.Value ? reader["CompanyName"].ToString() : "",
                                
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
                message = "Supplier inventory retrieved successfully.",
                data = inventoryList
            });
        }
        // 8. Get Transactions Summary (Supply Requests + Quotations + Order/Delivery Status)
        [HttpGet]
        [Route("transactions")]
        public IHttpActionResult GetTransactions()
        {
            string errorMsg;
            if (!ValidateAdminToken(out errorMsg))
            {
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = errorMsg });
            }

            var transactions = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"
                    SELECT
                        sr.RequestID,
                        sr.FarmerID,
                        COALESCE(sq.SupplierID, sr.SupplierID, '') AS SupplierID,
                        sr.ItemName,
                        sr.RequestedQty AS Quantity,
                        COALESCE(sq.ProposedPrice, 0) AS ProposedPrice,
                        sr.Status AS RequestStatus,
                        COALESCE(sq.Status, 'No Quotation') AS QuotationStatus,
                        COALESCE(sq.QuotationID, '') AS QuotationID
                    FROM SupplyRequests sr
                    LEFT JOIN SupplierQuotations sq ON sr.RequestID = sq.RequestID
                    ORDER BY sr.RequestID DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            transactions.Add(new
                            {
                                RequestID = reader["RequestID"] != DBNull.Value ? reader["RequestID"].ToString() : "",
                                FarmerID = reader["FarmerID"] != DBNull.Value ? reader["FarmerID"].ToString() : "",
                                SupplierID = reader["SupplierID"] != DBNull.Value ? reader["SupplierID"].ToString() : "",
                                ItemName = reader["ItemName"] != DBNull.Value ? reader["ItemName"].ToString() : "",
                                Quantity = reader["Quantity"] != DBNull.Value ? Convert.ToInt32(reader["Quantity"]) : 0,
                                ProposedPrice = reader["ProposedPrice"] != DBNull.Value ? Convert.ToDecimal(reader["ProposedPrice"]) : 0m,
                                RequestStatus = reader["RequestStatus"] != DBNull.Value ? reader["RequestStatus"].ToString() : "",
                                QuotationStatus = reader["QuotationStatus"] != DBNull.Value ? reader["QuotationStatus"].ToString() : "",
                                QuotationID = reader["QuotationID"] != DBNull.Value ? reader["QuotationID"].ToString() : ""
                            });
                        }
                    }
                }
            }

            return Ok(new
            {
                success = true,
                message = "Transactions retrieved successfully.",
                data = transactions
            });
        }

        // 9. Get Expanded Platform Analytics
        [HttpGet]
        [Route("analytics")]
        public IHttpActionResult GetAnalytics()
        {
            string errorMsg;
            if (!ValidateAdminToken(out errorMsg))
            {
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = errorMsg });
            }

            int totalFarmers = 0;
            int totalSuppliers = 0;
            int totalOfficers = 0;
            int pendingRequests = 0;
            int approvedRequests = 0;
            int confirmedOrders = 0;
            int totalQuotations = 0;
            int acceptedQuotations = 0;
            int totalInventoryItems = 0;
            decimal totalInventoryValue = 0m;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Farmers", conn))
                    totalFarmers = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Suppliers", conn))
                    totalSuppliers = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Officers", conn))
                    totalOfficers = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SupplyRequests WHERE Status = 'Pending'", conn))
                    pendingRequests = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SupplyRequests WHERE Status = 'Approved by Officer'", conn))
                    approvedRequests = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SupplyRequests WHERE Status IN ('Order Confirmed', 'Dispatched', 'In Transit', 'Delivered')", conn))
                    confirmedOrders = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SupplierQuotations", conn))
                    totalQuotations = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SupplierQuotations WHERE Status = 'Accepted by Farmer'", conn))
                    acceptedQuotations = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM SupplierInventory", conn))
                    totalInventoryItems = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COALESCE(SUM(CAST(Quantity AS DECIMAL(18,2)) * CAST(Price AS DECIMAL(18,2))), 0) FROM SupplierInventory", conn))
                    totalInventoryValue = Convert.ToDecimal(cmd.ExecuteScalar());
            }

            return Ok(new
            {
                success = true,
                data = new
                {
                    TotalFarmers = totalFarmers,
                    TotalSuppliers = totalSuppliers,
                    TotalOfficers = totalOfficers,
                    PendingRequests = pendingRequests,
                    ApprovedRequests = approvedRequests,
                    ConfirmedOrders = confirmedOrders,
                    TotalQuotations = totalQuotations,
                    AcceptedQuotations = acceptedQuotations,
                    TotalInventoryItems = totalInventoryItems,
                    TotalInventoryValue = totalInventoryValue
                }
            });
        }

        // ==========================================
        // HELPER METHOD: JWT Token Validation
        // ==========================================
        private bool ValidateAdminToken(out string errorMessage)
        {
            errorMessage = string.Empty;
            var request = Request;

            if (request.Headers.Authorization == null || request.Headers.Authorization.Scheme != "Bearer")
            {
                errorMessage = "Authorization token is missing or invalid.";
                return false;
            }

            string token = request.Headers.Authorization.Parameter;

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(ConfigurationManager.AppSettings["JwtSecret"]);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = ConfigurationManager.AppSettings["JwtIssuer"],
                    ValidateAudience = true,
                    ValidAudience = ConfigurationManager.AppSettings["JwtAudience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                SecurityToken validatedToken;
                var principal = tokenHandler.ValidateToken(token, validationParameters, out validatedToken);

                if (!principal.IsInRole("Admin"))
                {
                    errorMessage = "Access denied. Admin role required.";
                    return false;
                }

                return true;
            }
            catch (Exception)
            {
                errorMessage = "Token has expired or is invalid.";
                return false;
            }
        }
    }

    public class AdminLoginModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
}