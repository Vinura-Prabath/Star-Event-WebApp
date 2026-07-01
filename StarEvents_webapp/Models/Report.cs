using System;
using System.ComponentModel.DataAnnotations;

namespace EventTicketing.Models
{
    public class Report
    {
        public int ReportId { get; set; }

        [Required]
        public string Title { get; set; }

        public string Description { get; set; }

        public DateTime GeneratedDate { get; set; } = DateTime.Now;

        public string ReportData { get; set; } // JSON data

        public int GeneratedByUserId { get; set; }

        // Navigation Property
        public virtual User GeneratedBy { get; set; }
    }

    // DTO Classes for Reports
    public class SalesReportData
    {
        public decimal TotalRevenue { get; set; }
        public int TotalTicketsSold { get; set; }
        public int TotalEvents { get; set; }
        public DateTime ReportPeriodStart { get; set; }
        public DateTime ReportPeriodEnd { get; set; }
    }

    public class EventAnalytics
    {
        public int EventId { get; set; }
        public string EventTitle { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public double AttendanceRate { get; set; }
    }
}
