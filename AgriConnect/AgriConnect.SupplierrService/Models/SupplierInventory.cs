using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace AgriConnect.SupplierrService.Models
{
    public class SupplierInventory
    {
        [Key]
        public string SupplyID { get; set; }

        [Required]
        public string SupplierID { get; set; }

        [Required]
        public string ItemName { get; set; }

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "Quantity cannot be negative.")]
        public int Quantity { get; set; }

        [Required]
        public string Unit { get; set; } // EX: Kg, Pack, Ltrs

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0.")]
        public decimal Price { get; set; }
    }
}