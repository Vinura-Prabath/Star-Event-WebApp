using System;
using System.Collections.Generic;

namespace StarEvents_webapp.Models.ViewModels
{
    /// <summary>
    /// Base Report ViewModel
    /// </summary>
    public class ReportViewModel
    {
        public string ReportType { get; set; } = string.Empty;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// Sales Report ViewModel
    /// </summary>
    public class SalesReportViewModel : ReportViewModel
    {
        public int? EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public List<SalesReportItem> SalesData { get; set; } = new List<SalesReportItem>();
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
    }

    public class SalesReportItem
    {
        public string PaymentId { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string EventTitle { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// User Report ViewModel
    /// </summary>
    public class UserReportViewModel : ReportViewModel
    {
        public List<UserReportItem> UsersData { get; set; } = new List<UserReportItem>();
        public int TotalUsers { get; set; }
    }

    public class UserReportItem
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Event Report ViewModel
    /// </summary>
    public class EventReportViewModel : ReportViewModel
    {
        public List<EventReportItem> EventsData { get; set; } = new List<EventReportItem>();
        public int TotalEvents { get; set; }
    }

    public class EventReportItem
    {
        public int EventId { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Location { get; set; } = string.Empty;
        public int TicketsSold { get; set; }
        public int UniqueCustomers { get; set; }
        public int Capacity { get; set; }
    }

    /// <summary>
    /// Chart Data Models
    /// </summary>
    public class LineChartDataPoint
    {
        public string Date { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }

    public class BarChartDataPoint
    {
        public string Label { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }
}