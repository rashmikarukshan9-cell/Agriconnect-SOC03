using AgriConnect.FeedbackService.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Configuration; // 
using System.Data.SqlClient;

namespace AgriConnect.FeedbackService.Controllers
{
    [RoutePrefix("api/feedback")]
    public class FeedbackController : ApiController
    {
        private string connStr = ConfigurationManager.ConnectionStrings["AgriConnectConn"].ConnectionString;
        [HttpPost]
        [Route("submit")]
        [AllowAnonymous]
        public IHttpActionResult SubmitFeedback([FromBody] Feedback feedback)
        {
            if (feedback == null)
            {
                return BadRequest("Invalid feedback data.");
            }

            
            if (string.IsNullOrEmpty(feedback.UserID))
            {
                feedback.UserID = "GUEST-" + Guid.NewGuid().ToString().Substring(0, 4).ToUpper();
            }

            // UserRole 
            if (string.IsNullOrEmpty(feedback.UserRole))
            {
                feedback.UserRole = "Guest";
            }

            // ModelState validate  Comment 
            if (string.IsNullOrEmpty(feedback.Comment) || feedback.Rating < 1 || feedback.Rating > 5)
            {
                return BadRequest("Invalid feedback data. Please provide valid Comment and Rating (1-5).");
            }

            // FeedbackID 
            if (string.IsNullOrEmpty(feedback.FeedbackID))
            {
                feedback.FeedbackID = "FB-" + Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
            }

            feedback.SubmittedAt = DateTime.Now;

            // Database  (ADO.NET)
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "INSERT INTO Feedbacks (FeedbackID, UserID, UserName, UserRole, Rating, Comment, SubmittedAt) " +
                               "VALUES (@FeedbackID, @UserID, @UserName, @UserRole, @Rating, @Comment, @SubmittedAt)";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@FeedbackID", feedback.FeedbackID);
                cmd.Parameters.AddWithValue("@UserID", feedback.UserID);
                cmd.Parameters.AddWithValue("@UserName", string.IsNullOrEmpty(feedback.UserName) ? "Guest User" : feedback.UserName);
                cmd.Parameters.AddWithValue("@UserRole", feedback.UserRole);
                cmd.Parameters.AddWithValue("@Rating", feedback.Rating);
                cmd.Parameters.AddWithValue("@Comment", feedback.Comment);
                cmd.Parameters.AddWithValue("@SubmittedAt", feedback.SubmittedAt);

                conn.Open();
                cmd.ExecuteNonQuery();
            }

            return Ok(new
            {
                success = true,
                message = "Thank you! Your feedback has been saved to database successfully.",
                data = feedback
            });
        }

        // 2. Get All Feedbacks 
        [HttpGet]
        [Route("all")]
        public IHttpActionResult GetAllFeedbacks()
        {
            var feedbackList = new List<Feedback>();

            // Database (SELECT Query)
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT FeedbackID, UserID, UserName, UserRole, Rating, Comment, SubmittedAt FROM Feedbacks ORDER BY SubmittedAt DESC";
                SqlCommand cmd = new SqlCommand(query, conn);

                conn.Open();
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    feedbackList.Add(new Feedback
                    {
                        FeedbackID = reader["FeedbackID"].ToString(),
                        UserID = reader["UserID"].ToString(),
                        UserName = reader["UserName"].ToString(),
                        UserRole = reader["UserRole"].ToString(),
                        Rating = reader["Rating"] != DBNull.Value ? Convert.ToInt32(reader["Rating"]) : 0,
                        Comment = reader["Comment"] != DBNull.Value ? reader["Comment"].ToString() : "",
                        SubmittedAt = reader["SubmittedAt"] != DBNull.Value ? Convert.ToDateTime(reader["SubmittedAt"]) : DateTime.MinValue
                    });
                }
            }

            return Ok(new
            {
                success = true,
                data = feedbackList
            });
        }
    }
}