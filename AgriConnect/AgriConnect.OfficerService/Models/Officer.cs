using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.OfficerService.Models
{
    public class OfficerRequest
    {
        [Key]
        public string RequestID { get; set; }
        public string FarmerID { get; set; }
        public string ItemName { get; set; }
        public int Quantity { get; set; }
        public string Status { get; set; }
    }
    public class Officer
    {
        [Key]
        public string OfficerID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; } // Login වීමට අවශ්‍ය පාස්වර්ඩ් එක
        public string Phone { get; set; }
        public string Status { get; set; }
    }

    // login 
    public class OfficerLoginModel
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
    public class RecommendationRequest
    {
        public string OfficerID { get; set; }
        public string TargetType { get; set; }
        public string TargetId { get; set; }
        public string RecommendationText { get; set; }
    }

    public class ComplianceCheckRequest
    {
        public string OfficerID { get; set; }
        public string RequestID { get; set; }
        public string ComplianceStatus { get; set; }
        public string SuitabilityNotes { get; set; }
    }
    public class AssignOfficerModel
    {
        public string OfficerID { get; set; }
        public string TargetType { get; set; }
        public string TargetId { get; set; }
    }
    public class ComplaintSubmitModel
    {
        public string ComplainantName { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string Subject { get; set; }
        public int Rating { get; set; }
        public string Description { get; set; }
    }
}