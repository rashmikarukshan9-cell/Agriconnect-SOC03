using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AgriConnect.AdminService1.Models
{
    public class SystemUser
    {
        public string UserID { get; set; }
        public string Name { get; set; }
             
         // security password
        public string Role { get; set; }        // (Farmer, Supplier, Officer, Admin )
        public string Status { get; set; }//
    }
    public class AdminLoginModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
    public class SystemStats
    {
        public int TotalFarmers { get; set; }
        public int TotalSuppliers { get; set; }
        public int TotalOfficers { get; set; }
        public int PendingRequests { get; set; }

    }
    public class SystemAnalytics
    {
        public int TotalFarmers { get; set; }
        public int TotalSuppliers { get; set; }
        public int TotalOfficers { get; set; }
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public int ConfirmedOrders { get; set; }
        public int TotalQuotations { get; set; }
        public int AcceptedQuotations { get; set; }
        public int TotalInventoryItems { get; set; }
        public decimal TotalInventoryValue { get; set; }
    }

}