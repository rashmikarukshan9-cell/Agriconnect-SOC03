using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FarmerServvice.Models
{
    public class SupplyRequest
    {
        [Key]
        public string RequestID { get; set; }
        public string FarmerID { get; set; }
        public string SupplierID { get; set; }
        [Required]
        public string ItemName { get; set; }
        public int RequestedQty { get; set; }
        public string DeliveryLocation { get; set; }
        public DateTime? PreferredDate { get; set; }
        public string Status { get; set; } = "Pending";
    }
}