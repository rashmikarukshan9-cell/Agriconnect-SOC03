
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.SupplierrService.Models
{
    public class Supplier
    {
        [Key]
        public string SupplierID { get; set; }
        public string SupplierName { get; set; }
        public string CompanyName { get; set; }
        public string Category { get; set; } //  Fertilizer, Seeds, Equipment
        public string Phone { get; set; }
        public string Password { get; set; }
        public string Email { get; set; }
        public string Location { get; set; }
        public string Status { get; set; }


    }
    public class SupplierLoginModel
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }


}