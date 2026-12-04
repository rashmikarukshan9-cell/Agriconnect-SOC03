using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace AgriConnect.FeedbackService.Models
{
    public class Feedback
    {
        [Key]
        public string FeedbackID { get; set; }

        [Required]
        public string UserID { get; set; }

        [Required]
        public string UserName { get; set; }

        [Required]
        public string UserRole { get; set; } // Farmer, Supplier, Officer, Admin

        [Required]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
        public int Rating { get; set; }
        [Required]
        public string Comment { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.Now;
    }
}