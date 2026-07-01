using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventTicketing.Models
{
    public enum EventStatus
    {
        Active,
        Cancelled,
        Completed,
        Draft
    }

    public class Event
    {
        [Key]
        public int EventId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        [Required]
        public string Description { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TicketPrice { get; set; }

        [Required]
        public int TotalTickets { get; set; }

        public int AvailableTickets { get; set; }

        [StringLength(500)]
        public string? ImageUrl { get; set; }  // Optional

        [StringLength(100)]
        public string? TicketDetails { get; set; } // Optional

        public EventStatus Status { get; set; } = EventStatus.Active;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Foreign Keys
        [Required]
        public int OrganizerId { get; set; }

        [Required]
        public int VenueId { get; set; }

        [Required]
        public int CategoryId { get; set; } // FK to Category

        // Navigation Properties
        [ForeignKey("OrganizerId")]
        public virtual User? Organizer { get; set; }

        [ForeignKey("VenueId")]
        public virtual Venue? Venue { get; set; }

        [ForeignKey("CategoryId")]
        public virtual Category? Category { get; set; }

        public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();


        // Computed property
        [NotMapped]
        public bool IsAvailable => AvailableTickets > 0 && Status == EventStatus.Active && StartDate > DateTime.Now;
    }
}
