using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgriConnect.Common
{
    public class SystemLog
    {
        public string LogID { get; set; }
        public string UserID { get; set; }
        public string Action { get; set; }
        public string Description { get; set; }
        public string Timestamp { get; set; }
    }
}
