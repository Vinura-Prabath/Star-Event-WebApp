using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StarEvents_webapp.Models.ViewModels
{
    /// <summary>
    /// Main ViewModel for the Analytics Dashboard
    /// Contains all data needed for the dashboard display
    /// </summary>
    public class DashboardViewModel
    {
        public DashboardViewModel()
        {
            PopularEvents = new List<PopularEventViewModel>();
            RecentOrders = new List<RecentOrderViewModel>();
        }

        [Display(Name = "Total Sales")]
        [DataType(DataType.Currency)]
        public decimal TotalSales { get; set; }

        [Display(Name = "Total Events")]
        public int TotalEvents { get; set; }

        [Display(Name = "Total Customers")]
        public int TotalCustomers { get; set; }

        public List<PopularEventViewModel> PopularEvents { get; set; }

        public List<RecentOrderViewModel> RecentOrders { get; set; }
    }

    /// <summary>
    /// ViewModel for displaying popular events with booking statistics
    /// </summary>
    public class PopularEventViewModel
    {
        public int EventId { get; set; }

        [Required]
        [Display(Name = "Event Title")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Total Bookings")]
        public int BookingCount { get; set; }

        [Display(Name = "Total Revenue")]
        [DataType(DataType.Currency)]
        public decimal TotalRevenue { get; set; }

        [Display(Name = "Event Image")]
        public string? ImageUrl { get; set; }
    }

    /// <summary>
    /// ViewModel for displaying recent order information
    /// </summary>
    public class RecentOrderViewModel
    {
        [Display(Name = "Payment ID")]
        public string PaymentId { get; set; } = string.Empty;

        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; } = string.Empty;

        [Display(Name = "Event Title")]
        public string EventTitle { get; set; } = string.Empty;

        [Display(Name = "Amount")]
        [DataType(DataType.Currency)]
        public decimal Amount { get; set; }

        [Display(Name = "Payment Date")]
        [DataType(DataType.Date)]
        public DateTime PaymentDate { get; set; }

        [Display(Name = "Status")]
        public string Status { get; set; } = string.Empty;

        // Helper property for formatted payment date
        public string FormattedPaymentDate => PaymentDate.ToString("MMM dd, yyyy");

        // Helper property for formatted amount
        public string FormattedAmount => $"LKR {Amount:N2}";
    }
}