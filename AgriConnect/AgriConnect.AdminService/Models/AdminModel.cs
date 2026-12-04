using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AgriConnect.AdminService.Models
{
    public class SystemUser
    {
        public int UserID { get; set; }
        public string Name { get; set; }
        public string Role { get; set; } // Farmer, Supplier, Officer
        public string Status { get; set; }
    }
    public class SystemStats
    {
        public int TotalFarmers { get; set; }
        public int TotalSuppliers { get; set; }
        public int TotalOfficers { get; set; }
        public int PendingRequests { get; set; }

    }
}