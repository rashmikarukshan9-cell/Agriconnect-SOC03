using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.ServiceModel.Web;
using System.Text;

namespace AgriConnect.WcfService
{
    public class PlatformStatusService : IPlatformStatusService
    {
        public string PingService(string clientName)
        {
            string actor = string.IsNullOrWhiteSpace(clientName) ? "Client" : clientName.Trim();
            return $"AgriConnect WCF active for {actor} at {DateTime.Now:HH:mm:ss}";
        }
    }
}