using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using AgriConnect.OfficerService.Models;
using System.Configuration; 
using System.Data.SqlClient;
using BCrypt.Net;//BCrypt
using AgriConnect.Common;

namespace AgriConnect.OfficerService.Controllers
{
    [RoutePrefix("api/officer")] 
    public class OfficerController : ApiController
    {
        private string connStr = ConfigurationManager.ConnectionStrings["AgriConnectConn"].ConnectionString;
        [HttpPost]
        [Route("login")]
        public IHttpActionResult OfficerLogin([FromBody] OfficerLoginModel credentials)
        {
            if (credentials == null || string.IsNullOrEmpty(credentials.Email) || string.IsNullOrEmpty(credentials.Password))
            {
                return BadRequest("Email and Password are required.");
            }

            bool isValidOfficer = false;
            string dbHashedPassword = string.Empty;
            string dbStatus = string.Empty;
            string dbOfficerId = string.Empty;
            string dbOfficerName = string.Empty;
            bool userExists = false;

            
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT OfficerID, FullName, Password, Status FROM Officers WHERE Email = @Email";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Email", credentials.Email);

                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        dbOfficerId = reader["OfficerID"] != DBNull.Value ? reader["OfficerID"].ToString() : string.Empty;
                        dbOfficerName = reader["FullName"] != DBNull.Value ? reader["FullName"].ToString() : string.Empty;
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
                    isValidOfficer = true;
                }
            }

            if (isValidOfficer)
            {
                return Ok(new
                {
                    success = true,
                    message = "Officer login successful!",
                    role = "Officer",
                    officerId = dbOfficerId,
                    officerName = dbOfficerName,
                    token = "officer-secure-token-xyz"
                });
            }

            return Content(HttpStatusCode.Unauthorized, new { success = false, message = "Invalid officer credentials." });
        }

        [HttpPost]
        [Route("register")]
        
        public IHttpActionResult RegisterOfficer([FromBody] Officer officerModel)
        {
            string authError;
            var authHeader = Request.Headers.Authorization;

            bool isValidAdmin = JwtHelper.ValidateAdminToken(
                authHeader?.Scheme,
                authHeader?.Parameter,
                ConfigurationManager.AppSettings["JwtSecret"],
                ConfigurationManager.AppSettings["JwtIssuer"],
                ConfigurationManager.AppSettings["JwtAudience"],
                out authError
            );

            if (!isValidAdmin)
            {
                return Content(HttpStatusCode.Unauthorized, new { success = false, message = authError });
            }
            if (officerModel == null || !ModelState.IsValid)
            {
                return BadRequest("Invalid officer registration data.");
            }

            if (string.IsNullOrEmpty(officerModel.OfficerID))
            {
                officerModel.OfficerID = "O-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper();
            }

            
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(officerModel.Password);

            
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "INSERT INTO Officers (OfficerID, FullName, Email, Password, Phone, Status) " +
                               "VALUES (@OfficerID, @FullName, @Email, @Password, @Phone, @Status)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@OfficerID", officerModel.OfficerID);
                cmd.Parameters.AddWithValue("@FullName", (object)officerModel.FullName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Email", (object)officerModel.Email ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Password", hashedPassword); // Hash
                cmd.Parameters.AddWithValue("@Phone", (object)officerModel.Phone ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Status", "Active");

                conn.Open();
                string checkEmailQuery = "SELECT COUNT(1) FROM Officers WHERE Email = @Email";
                using (SqlCommand checkCmd = new SqlCommand(checkEmailQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@Email", officerModel.Email);
                    if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                    {
                        return Content(HttpStatusCode.Conflict, new { success = false, message = "This email is already registered as an Officer." });
                    }
                }
                cmd.ExecuteNonQuery();
            }

            officerModel.Password = null; 
            return Ok(new
            {
                success = true,
                message = "Officer registered successfully!",
                data = officerModel
            });
        }

        
        [HttpGet]
        [Route("pending-requests")]
        public IHttpActionResult GetPendingRequests()
        {
            var pendingRequests = new List<OfficerRequest>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT RequestID, FarmerID, ItemName, RequestedQty, Status FROM SupplyRequests WHERE Status = 'Pending'";
                SqlCommand cmd = new SqlCommand(query, conn);

                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    pendingRequests.Add(new OfficerRequest
                    {
                        RequestID = reader["RequestID"].ToString(),
                        FarmerID = reader["FarmerID"].ToString(),
                        ItemName = reader["ItemName"].ToString(),
                        Quantity = Convert.ToInt32(reader["RequestedQty"]),
                        Status = reader["Status"].ToString()
                    });
                }
            }

            
            return Ok(pendingRequests);
        }

        // 3. Approve Request (Database UPDATE - SupplyRequests Table - Updated with rows check & dynamic officer ID
        [HttpPut]
        [Route("approve-request/{requestId}/{officerId}")]
        public IHttpActionResult ApproveRequest(string requestId, string officerId)
        {
            if (string.IsNullOrEmpty(requestId) || string.IsNullOrEmpty(officerId))
            {
                return BadRequest("Request ID and Officer ID are required.");
            }

            string cleanRequestId = requestId.Trim();
            string cleanOfficerId = officerId.Trim();
            int rows = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string latestComplianceDesc = null;
                string compQuery = @"
                    SELECT TOP 1 Description
                    FROM SystemLogs
                    WHERE Action = 'COMPLIANCE_CHECK'
                      AND Description LIKE @ReqPattern
                    ORDER BY LogID DESC";

                using (SqlCommand compCmd = new SqlCommand(compQuery, conn))
                {
                    compCmd.Parameters.AddWithValue("@ReqPattern", $"Request {cleanRequestId} |%");
                    object compObj = compCmd.ExecuteScalar();
                    if (compObj != null && compObj != DBNull.Value)
                    {
                        latestComplianceDesc = compObj.ToString();
                    }
                }

                if (!string.IsNullOrWhiteSpace(latestComplianceDesc) &&
                    latestComplianceDesc.IndexOf("Compliance: Non-Compliant", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return Content(HttpStatusCode.BadRequest, new
                    {
                        success = false,
                        message = $"Cannot approve Request ID {cleanRequestId} because its latest compliance status is Non-Compliant."
                    });
                }

                string query = "UPDATE SupplyRequests SET Status = 'Approved by Officer' WHERE RequestID = @RequestID AND Status = 'Pending'";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@RequestID", cleanRequestId);
                    rows = cmd.ExecuteNonQuery();
                }

                if (rows > 0)
                {
                    string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                    using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                    {
                        logCmd.Parameters.AddWithValue("@UserID", cleanOfficerId);
                        logCmd.Parameters.AddWithValue("@Action", "APPROVE_SUPPLY_REQUEST");
                        logCmd.Parameters.AddWithValue("@Description", $"Supply Request ID {cleanRequestId} approved by Officer {cleanOfficerId}.");
                        logCmd.ExecuteNonQuery();
                    }
                }
            }

            if (rows == 0)
            {
                return Content(HttpStatusCode.BadRequest, new
                {
                    success = false,
                    message = "Supply request not found or already processed."
                });
            }

            return Ok(new
            {
                success = true,
                message = $"Supply Request ID {cleanRequestId} has been approved by the Agricultural Officer successfully!"
            });
        }
        // 3b. Reject Request (Database UPDATE - SupplyRequests Table)
        [HttpPut]
        [Route("reject-request/{requestId}/{officerId}")]
        public IHttpActionResult RejectRequest(string requestId, string officerId)
        {
            if (string.IsNullOrEmpty(requestId) || string.IsNullOrEmpty(officerId))
            {
                return BadRequest("Request ID and Officer ID are required.");
            }

            string cleanRequestId = requestId.Trim();
            string cleanOfficerId = officerId.Trim();
            int rows = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = "UPDATE SupplyRequests SET Status = 'Rejected by Officer' WHERE RequestID = @RequestID AND Status = 'Pending'";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@RequestID", cleanRequestId);
                    rows = cmd.ExecuteNonQuery();
                }

                if (rows > 0)
                {
                    string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                    using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                    {
                        logCmd.Parameters.AddWithValue("@UserID", cleanOfficerId);
                        logCmd.Parameters.AddWithValue("@Action", "REJECT_SUPPLY_REQUEST");
                        logCmd.Parameters.AddWithValue("@Description", $"Supply Request ID {cleanRequestId} rejected by Officer {cleanOfficerId}.");
                        logCmd.ExecuteNonQuery();
                    }
                }
            }

            if (rows == 0)
            {
                return Content(HttpStatusCode.BadRequest, new
                {
                    success = false,
                    message = "Supply request not found or already processed."
                });
            }

            return Ok(new
            {
                success = true,
                message = $"Supply Request ID {cleanRequestId} has been rejected by the Agricultural Officer successfully!"
            });
        }
        // 4. Add Inspection Report (Database INSERT)
        [HttpPost]
        [Route("add-report")]
        public IHttpActionResult AddInspectionReport([FromBody] dynamic reportData)
        {
            if (reportData == null)
            {
                return BadRequest("Invalid report data.");
            }

            string reportID = "REP-" + Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
            string title = reportData.Title != null ? reportData.Title.ToString() : "Inspection Report";
            string status = reportData.Status != null ? reportData.Status.ToString() : "Approved";
            string date = DateTime.Now.ToString("yyyy-MM-dd");

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "INSERT INTO OfficerReports (ReportID, Title, Status, ReportDate) VALUES (@ReportID, @Title, @Status, @ReportDate)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@ReportID", reportID);
                cmd.Parameters.AddWithValue("@Title", title);
                cmd.Parameters.AddWithValue("@Status", status);
                cmd.Parameters.AddWithValue("@ReportDate", date);

                conn.Open();
                cmd.ExecuteNonQuery();
            }

            return Ok(new
            {
                success = true,
                message = "Agricultural officer inspection report submitted successfully!",
                data = reportData
            });
        }

        // 5. Get Reports (Database SELECT)
        [HttpGet]
        [Route("reports")]
        public IHttpActionResult GetReports()
        {
            var reportsList = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT ReportID, Title, Status, ReportDate FROM OfficerReports ORDER BY ReportDate DESC";
                SqlCommand cmd = new SqlCommand(query, conn);

                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    reportsList.Add(new
                    {
                        ReportID = reader["ReportID"].ToString(),
                        Title = reader["Title"].ToString(),
                        Status = reader["Status"].ToString(),
                        Date = reader["ReportDate"].ToString()
                    });
                }
            }

            // 
            return Ok(reportsList);
        }

        // 6. Get Pending Quotations (Database SELECT)
        [HttpGet]
        [Route("pending-quotations")]
        public IHttpActionResult GetPendingQuotationsForOfficer()
        {
            var pendingQuotations = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT QuotationID, SupplierID, RequestID, ProposedPrice, Status FROM SupplierQuotations WHERE Status = 'Pending Officer Approval'";
                SqlCommand cmd = new SqlCommand(query, conn);

                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    pendingQuotations.Add(new
                    {
                        QuotationID = reader["QuotationID"].ToString(),
                        SupplierID = reader["SupplierID"].ToString(),
                        RequestID = reader["RequestID"].ToString(),
                        ProposedPrice = Convert.ToDecimal(reader["ProposedPrice"]),
                        Status = reader["Status"].ToString()
                    });
                }
            }

            
            return Ok(new
            {
                success = true,
                message = pendingQuotations.Count == 0 ? "No pending quotations found." : "Pending quotations retrieved for officer approval.",
                data = pendingQuotations
            });
        }

        // 7. Quotation Approve (Database UPDATE) - Updated with status check, rows check, and dynamic officer ID
        [HttpPut]
        [Route("approve-quotation/{quotationId}/{officerId}")]
        public IHttpActionResult ApproveQuotation(string quotationId, string officerId)
        {
            if (string.IsNullOrEmpty(quotationId) || string.IsNullOrEmpty(officerId))
            {
                return BadRequest("Quotation ID and Officer ID are required.");
            }

            int rows = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                // Status = 'Pending Officer Approval'
                string query = "UPDATE SupplierQuotations SET Status = 'Approved by Officer' WHERE QuotationID = @QuotationID AND Status = 'Pending Officer Approval'";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@QuotationID", quotationId);
                    rows = cmd.ExecuteNonQuery();
                }

                
                if (rows > 0)
                {
                    string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                    using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                    {
                        logCmd.Parameters.AddWithValue("@UserID", officerId);
                        logCmd.Parameters.AddWithValue("@Action", "APPROVE_QUOTATION");
                        logCmd.Parameters.AddWithValue("@Description", $"Quotation ID {quotationId} was approved by officer {officerId}.");
                        logCmd.ExecuteNonQuery();
                    }
                }
            }

            if (rows == 0)
            {
                return Content(HttpStatusCode.BadRequest, new
                {
                    success = false,
                    message = "Quotation not found, already processed, or cannot overwrite an accepted quotation."
                });
            }

            return Ok(new
            {
                success = true,
                message = $"Quotation ID {quotationId} approved by Officer and now visible to Farmer!"
            });
        }

        // 8. Quotation Reject (Database UPDATE) - Updated with status check, rows check, and dynamic officer ID
        [HttpPut]
        [Route("reject-quotation/{quotationId}/{officerId}")]
        public IHttpActionResult RejectQuotation(string quotationId, string officerId)
        {
            if (string.IsNullOrEmpty(quotationId) || string.IsNullOrEmpty(officerId))
            {
                return BadRequest("Quotation ID and Officer ID are required.");
            }

            int rows = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = "UPDATE SupplierQuotations SET Status = 'Rejected by Officer' WHERE QuotationID = @QuotationID AND Status = 'Pending Officer Approval'";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@QuotationID", quotationId);
                    rows = cmd.ExecuteNonQuery();
                }

                
                if (rows > 0)
                {
                    string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                    using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                    {
                        logCmd.Parameters.AddWithValue("@UserID", officerId);
                        logCmd.Parameters.AddWithValue("@Action", "REJECT_QUOTATION");
                        logCmd.Parameters.AddWithValue("@Description", $"Quotation ID {quotationId} was rejected by officer {officerId}.");
                        logCmd.ExecuteNonQuery();
                    }
                }
            }

            if (rows == 0)
            {
                return Content(HttpStatusCode.BadRequest, new
                {
                    success = false,
                    message = "Quotation not found, already processed, or cannot overwrite an accepted quotation."
                });
            }

            return Ok(new
            {
                success = true,
                message = $"Quotation ID {quotationId} has been rejected by the Agricultural Officer successfully!"
            });
        }
        [HttpPost]
        [Route("recommendations")]
        public IHttpActionResult AddRecommendation([FromBody] RecommendationRequest model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.OfficerID) || string.IsNullOrWhiteSpace(model.RecommendationText))
            {
                return BadRequest("OfficerID and RecommendationText are required.");
            }

            string recId = "REC-" + Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
            string targetType = string.IsNullOrWhiteSpace(model.TargetType) ? "General" : model.TargetType.Trim();
            string targetId = string.IsNullOrWhiteSpace(model.TargetId) ? "N/A" : model.TargetId.Trim();
            string description = $"[{recId}] [{targetType}:{targetId}] {model.RecommendationText.Trim()}";

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                {
                    logCmd.Parameters.AddWithValue("@UserID", model.OfficerID.Trim());
                    logCmd.Parameters.AddWithValue("@Action", "ADD_RECOMMENDATION");
                    logCmd.Parameters.AddWithValue("@Description", description);
                    logCmd.ExecuteNonQuery();
                }
            }

            return Ok(new
            {
                success = true,
                message = "Officer recommendation recorded successfully!",
                recommendationId = recId,
                officerId = model.OfficerID.Trim(),
                targetType = targetType,
                targetId = targetId,
                recommendation = model.RecommendationText.Trim()
            });
        }

        // 10. Get Officer Recommendations
        [HttpGet]
        [Route("recommendations")]
        public IHttpActionResult GetRecommendations()
        {
            var list = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT LogID, UserID, Description FROM SystemLogs WHERE Action = 'ADD_RECOMMENDATION' ORDER BY LogID DESC";
                SqlCommand cmd = new SqlCommand(query, conn);

                conn.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new
                        {
                            LogId = reader["LogID"],
                            OfficerId = reader["UserID"] != DBNull.Value ? reader["UserID"].ToString() : "",
                            Details = reader["Description"] != DBNull.Value ? reader["Description"].ToString() : ""
                        });
                    }
                }
            }

            return Ok(new { success = true, data = list });
        }

        // 11. Record Compliance & Suitability Check
        [HttpPost]
        [Route("compliance/check")]
        public IHttpActionResult RecordComplianceCheck([FromBody] ComplianceCheckRequest model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.OfficerID) ||
                string.IsNullOrWhiteSpace(model.RequestID) || string.IsNullOrWhiteSpace(model.ComplianceStatus))
            {
                return BadRequest("OfficerID, RequestID, and ComplianceStatus are required.");
            }

            string status = model.ComplianceStatus.Trim();
            if (status != "Compliant" && status != "Non-Compliant")
            {
                return BadRequest("ComplianceStatus must be 'Compliant' or 'Non-Compliant'.");
            }

            string notes = string.IsNullOrWhiteSpace(model.SuitabilityNotes) ? "Verified" : model.SuitabilityNotes.Trim();
            string description = $"Request {model.RequestID.Trim()} | Compliance: {status} | Notes: {notes}";

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
                string logQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, @Action, @Description)";
                using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                {
                    logCmd.Parameters.AddWithValue("@UserID", model.OfficerID.Trim());
                    logCmd.Parameters.AddWithValue("@Action", "COMPLIANCE_CHECK");
                    logCmd.Parameters.AddWithValue("@Description", description);
                    logCmd.ExecuteNonQuery();
                }
            }

            return Ok(new
            {
                success = true,
                message = "Compliance and suitability check recorded.",
                requestId = model.RequestID.Trim(),
                complianceStatus = status,
                notes = notes
            });
        }

        // 12. Compliance Monitoring Summary
        [HttpGet]
        [Route("compliance-status")]
        public IHttpActionResult GetComplianceMonitoringSummary()
        {
            int pendingRequests = 0;
            int pendingQuotations = 0;
            int totalReports = 0;
            int complianceChecks = 0;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                using (var cmd = new SqlCommand("SELECT COUNT(1) FROM SupplyRequests WHERE Status = 'Pending'", conn))
                    pendingRequests = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(1) FROM SupplierQuotations WHERE Status = 'Pending Officer Approval'", conn))
                    pendingQuotations = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(1) FROM OfficerReports", conn))
                    totalReports = Convert.ToInt32(cmd.ExecuteScalar());

                using (var cmd = new SqlCommand("SELECT COUNT(1) FROM SystemLogs WHERE Action = 'COMPLIANCE_CHECK'", conn))
                    complianceChecks = Convert.ToInt32(cmd.ExecuteScalar());
            }

            return Ok(new
            {
                success = true,
                monitoring = new
                {
                    PendingSupplyRequests = pendingRequests,
                    PendingQuotationsForApproval = pendingQuotations,
                    TotalInspectionReports = totalReports,
                    RecordedComplianceChecks = complianceChecks
                }
            });
        }
        [HttpPost]
        [Route("assign-target")]
        public IHttpActionResult AssignOfficerToTarget([FromBody] AssignOfficerModel model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.OfficerID) ||
                string.IsNullOrWhiteSpace(model.TargetType) || string.IsNullOrWhiteSpace(model.TargetId))
            {
                return BadRequest("OfficerID, TargetType, and TargetId are required.");
            }

            string targetType = model.TargetType.Trim();
            if (!targetType.Equals("Request", StringComparison.OrdinalIgnoreCase) &&
                !targetType.Equals("Quotation", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("TargetType must be 'Request' or 'Quotation'.");
            }

            targetType = targetType.Equals("Request", StringComparison.OrdinalIgnoreCase) ? "Request" : "Quotation";
            string targetId = model.TargetId.Trim();
            string officerId = model.OfficerID.Trim();
            string tag = $"[{targetType}:{targetId}]";

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string checkQuery = "SELECT TOP 1 Description FROM SystemLogs WHERE Action = 'ASSIGN_OFFICER' AND Description LIKE @Pattern ORDER BY LogID DESC";
                using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@Pattern", $"%{tag}%");
                    object existing = checkCmd.ExecuteScalar();
                    if (existing != null && existing != DBNull.Value)
                    {
                        string desc = existing.ToString();
                        if (!desc.Contains($"[Officer:{officerId}]"))
                        {
                            return Content(HttpStatusCode.Conflict, new
                            {
                                success = false,
                                message = $"{targetType} {targetId} is already assigned to another officer."
                            });
                        }
                    }
                }

                string description = $"[ASSIGNED] {tag} [Officer:{officerId}]";
                string insertQuery = "INSERT INTO SystemLogs (UserID, Action, Description) VALUES (@UserID, 'ASSIGN_OFFICER', @Description)";
                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", officerId);
                    cmd.Parameters.AddWithValue("@Description", description);
                    cmd.ExecuteNonQuery();
                }
            }

            return Ok(new
            {
                success = true,
                message = $"{targetType} {targetId} assigned to Officer {officerId}.",
                officerId = officerId,
                targetType = targetType,
                targetId = targetId
            });
        }

        [HttpGet]
        [Route("assigned/{officerId}")]
        public IHttpActionResult GetAssignedItemsForOfficer(string officerId)
        {
            if (string.IsNullOrWhiteSpace(officerId))
            {
                return BadRequest("Officer ID is required.");
            }

            string targetOfficer = officerId.Trim();
            var assignedMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                string logQuery = "SELECT UserID, Description FROM SystemLogs WHERE Action = 'ASSIGN_OFFICER' ORDER BY LogID ASC";
                using (SqlCommand logCmd = new SqlCommand(logQuery, conn))
                using (SqlDataReader reader = logCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string desc = reader["Description"]?.ToString() ?? string.Empty;
                        string loggedOfficer = reader["UserID"]?.ToString()?.Trim() ?? string.Empty;

                        string key = ExtractTagKey(desc);
                        string offId = ExtractOfficerId(desc);
                        if (!string.IsNullOrWhiteSpace(key))
                        {
                            assignedMap[key] = !string.IsNullOrWhiteSpace(offId) ? offId : loggedOfficer;
                        }
                    }
                }

                var requests = new List<object>();
                string reqQuery = "SELECT RequestID, FarmerID, ItemName, RequestedQty, Status FROM SupplyRequests WHERE Status = 'Pending'";
                using (SqlCommand reqCmd = new SqlCommand(reqQuery, conn))
                using (SqlDataReader reader = reqCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string reqId = reader["RequestID"].ToString();
                        string key = $"Request:{reqId}";
                        string assignedTo = assignedMap.ContainsKey(key) ? assignedMap[key] : string.Empty;

                        if (string.IsNullOrEmpty(assignedTo) || assignedTo.Equals(targetOfficer, StringComparison.OrdinalIgnoreCase))
                        {
                            requests.Add(new
                            {
                                RequestID = reqId,
                                FarmerID = reader["FarmerID"].ToString(),
                                ItemName = reader["ItemName"].ToString(),
                                Quantity = Convert.ToInt32(reader["RequestedQty"]),
                                Status = reader["Status"].ToString(),
                                AssignedOfficerID = string.IsNullOrEmpty(assignedTo) ? "Unassigned" : assignedTo,
                                IsAssignedToMe = assignedTo.Equals(targetOfficer, StringComparison.OrdinalIgnoreCase)
                            });
                        }
                    }
                }

                var quotations = new List<object>();
                string qQuery = "SELECT QuotationID, SupplierID, RequestID, ProposedPrice, Status FROM SupplierQuotations WHERE Status = 'Pending Officer Approval'";
                using (SqlCommand qCmd = new SqlCommand(qQuery, conn))
                using (SqlDataReader reader = qCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string qId = reader["QuotationID"].ToString();
                        string key = $"Quotation:{qId}";
                        string assignedTo = assignedMap.ContainsKey(key) ? assignedMap[key] : string.Empty;

                        if (string.IsNullOrEmpty(assignedTo) || assignedTo.Equals(targetOfficer, StringComparison.OrdinalIgnoreCase))
                        {
                            quotations.Add(new
                            {
                                QuotationID = qId,
                                SupplierID = reader["SupplierID"].ToString(),
                                RequestID = reader["RequestID"].ToString(),
                                ProposedPrice = Convert.ToDecimal(reader["ProposedPrice"]),
                                Status = reader["Status"].ToString(),
                                AssignedOfficerID = string.IsNullOrEmpty(assignedTo) ? "Unassigned" : assignedTo,
                                IsAssignedToMe = assignedTo.Equals(targetOfficer, StringComparison.OrdinalIgnoreCase)
                            });
                        }
                    }
                }

                return Ok(new
                {
                    success = true,
                    officerId = targetOfficer,
                    requests = requests,
                    quotations = quotations
                });
            }
        }

        private static string ExtractTagKey(string description)
        {
            int reqIdx = description.IndexOf("[Request:", StringComparison.OrdinalIgnoreCase);
            if (reqIdx >= 0)
            {
                int endIdx = description.IndexOf("]", reqIdx);
                if (endIdx > reqIdx) return description.Substring(reqIdx + 1, endIdx - reqIdx - 1);
            }

            int qIdx = description.IndexOf("[Quotation:", StringComparison.OrdinalIgnoreCase);
            if (qIdx >= 0)
            {
                int endIdx = description.IndexOf("]", qIdx);
                if (endIdx > qIdx) return description.Substring(qIdx + 1, endIdx - qIdx - 1);
            }

            return string.Empty;
        }

        private static string ExtractOfficerId(string description)
        {
            const string prefix = "[Officer:";
            int idx = description.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return string.Empty;
            int start = idx + prefix.Length;
            int end = description.IndexOf("]", start);
            if (end <= start) return string.Empty;
            return description.Substring(start, end - start).Trim();
        }
        [HttpPost]
        [Route("complaints")]
        public IHttpActionResult SubmitComplaint([FromBody] ComplaintSubmitModel model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.ComplainantName) ||
                string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Description))
            {
                return BadRequest("Name, Email, and Description are required.");
            }

            string feedbackId = "CMP-" + Guid.NewGuid().ToString().Substring(0, 5).ToUpper();
            string userId = "GUEST-" + Guid.NewGuid().ToString().Substring(0, 4).ToUpper();
            string role = string.IsNullOrWhiteSpace(model.Role) ? "Visitor" : model.Role.Trim();
            int rating = (model.Rating >= 1 && model.Rating <= 5) ? model.Rating : 1;
            string subject = string.IsNullOrWhiteSpace(model.Subject) ? "Complaint" : model.Subject.Trim();
            string commentText = $"[COMPLAINT] ({model.Email.Trim()}) {subject}: {model.Description.Trim()}";

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"INSERT INTO [dbo].[Feedbacks]
                                 ([FeedbackID], [UserID], [UserName], [UserRole], [Rating], [Comment], [SubmittedAt])
                                 VALUES (@FeedbackID, @UserID, @UserName, @UserRole, @Rating, @Comment, GETDATE())";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@FeedbackID", feedbackId);
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    cmd.Parameters.AddWithValue("@UserName", model.ComplainantName.Trim());
                    cmd.Parameters.AddWithValue("@UserRole", role);
                    cmd.Parameters.AddWithValue("@Rating", rating);
                    cmd.Parameters.AddWithValue("@Comment", commentText);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }

            return Ok(new
            {
                success = true,
                message = $"Complaint sent to Officer successfully! ID: {feedbackId}",
                complaintId = feedbackId
            });
        }
        [HttpGet]
        [Route("complaints")]
        public IHttpActionResult GetComplaints()
        {
            var list = new List<object>();

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"SELECT [FeedbackID], [UserID], [UserName], [UserRole], [Rating], [Comment], [SubmittedAt]
                         FROM [dbo].[Feedbacks]
                         WHERE [Comment] LIKE '[[]COMPLAINT]%'
                         ORDER BY [SubmittedAt] DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new
                            {
                                FeedbackID = reader["FeedbackID"].ToString(),
                                UserID = reader["UserID"] != DBNull.Value ? reader["UserID"].ToString() : "",
                                UserName = reader["UserName"] != DBNull.Value ? reader["UserName"].ToString() : "",
                                UserRole = reader["UserRole"] != DBNull.Value ? reader["UserRole"].ToString() : "",
                                Rating = reader["Rating"] != DBNull.Value ? Convert.ToInt32(reader["Rating"]) : 0,
                                Comment = reader["Comment"] != DBNull.Value ? reader["Comment"].ToString() : "",
                                SubmittedAt = reader["SubmittedAt"] != DBNull.Value ? Convert.ToDateTime(reader["SubmittedAt"]).ToString("yyyy-MM-dd HH:mm") : ""
                            });
                        }
                    }
                }
            }

            return Ok(new { success = true, data = list });
        }
    }


}