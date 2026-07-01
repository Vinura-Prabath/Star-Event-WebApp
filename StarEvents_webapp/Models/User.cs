using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;

namespace EventTicketing.Models
{
    public class User : IdentityUser<int>
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;

        public virtual ICollection<Booking> Bookings { get; set; }
        public virtual ICollection<Event> OrganizedEvents { get; set; }

        public string FullName => $"{FirstName} {LastName}";
    }
}
