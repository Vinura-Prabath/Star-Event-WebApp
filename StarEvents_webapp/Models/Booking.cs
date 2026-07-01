using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventTicketing.Models
{
    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Cancelled,
        Refunded,
        PayLater,
        Paid
    }

    public class Booking
    {
        public int BookingId { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        public DateTime BookingDate { get; set; } = DateTime.Now;

        public string? BookingReference { get; set; }

        // Foreign Keys
        [Required]
        public int UserId { get; set; }  // 🧩 FIXED — was int, now string
        public int EventId { get; set; }

        // Navigation Properties
        public virtual User User { get; set; }
        public virtual Event Event { get; set; }
        public virtual Payment Payment { get; set; }

        public string GenerateReference()
        {
            return $"TKT-{DateTime.Now:yyyyMMddHHmmssfff}";
        }
    }
}
