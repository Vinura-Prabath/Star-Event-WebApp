using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventTicketing.Models
{
    public enum PaymentStatus
    {
        Pending,
        Completed,
        Failed,
        Refunded
    }

    public enum PaymentMethod
    {
        CreditCard,
        DebitCard,
        Cash,
        PayPal,
        BankTransfer
    }

    public class Payment
    {
        public int PaymentId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public PaymentMethod Method { get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        public DateTime PaymentDate { get; set; } = DateTime.Now;

        public string TransactionId { get; set; }

        public string PaymentReference { get; set; }

        // Foreign Key
        public int BookingId { get; set; }

        // Navigation Property
        [ForeignKey("BookingId")]
        public virtual Booking Booking { get; set; }
    }
}
