using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FarmerServvice.Models
{
    public class CropListing
    {
        [Key]
        public string CropID { get; set; }
        public string FarmerID { get; set; }
        [Required]
        public string FarmerName { get; set; }
        public string CropName { get; set; }
        public decimal PricePerUnit { get; set; }
        public int Quantity { get; set; }
        public string Unit { get; set; }
        public string Status { get; set; }      
        public DateTime PostedAt { get; set; }
        public string ContactNumber { get; set; }
        public string PhotoPath { get; set; }
    }
}