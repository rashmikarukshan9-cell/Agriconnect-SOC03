using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FarmerServvice.Models
{
    public class Farmer
    {
        [Key]
        public string FarmerID { get; set; }
        [Required]
        public string FullName { get; set; }
        [Required]
        public string ContactNumber { get; set; }
        [Required]
        public string Email { get; set; }
        [Required]
        public string Password { get; set; }
        public string Category { get; set; }  // e.g., Vegetables, Paddy, Fruits
        public string Status { get; set; }
    }
    public class FarmerLoginModel
    {
        [Required]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }
    }
}