using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EventTicketing.Models
{
    public class Venue
    {
        public int VenueId { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; }

        [Required]
        public string Address { get; set; }

        [Required]
        public string City { get; set; }

        [Required]
        public string State { get; set; }

        [Required]
        public string ZipCode { get; set; }

        public int Capacity { get; set; }

        public string Description { get; set; }

        public string ContactPhone { get; set; }

        public string ContactEmail { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation property, initialized to avoid validation errors
        public ICollection<Event> Events { get; set; } = new List<Event>();

        // Computed property
        public string FullAddress => $"{Address}, {City}, {State} {ZipCode}";
    }
}
