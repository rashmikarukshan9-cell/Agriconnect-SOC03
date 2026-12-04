using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierrService.Models
{
    public class SupplierQuotation
    {
        [Key]
        public string QuotationID { get; set; }
        public string SupplierID { get; set; }
        public string RequestID { get; set; } //from Farmer service to supply request ID 
        public decimal ProposedPrice { get; set; }
        public int StockQuantity { get; set; }         
        public string DeliveryEstimate { get; set; }
        public string Status { get; set; } // Pending, Accepted, Rejected
        public DateTime SubmissionDate { get; set; } = DateTime.Now;
    }
    public class DeliveryStatusRequest
    {
        public string DeliveryStatus { get; set; }
    }
}