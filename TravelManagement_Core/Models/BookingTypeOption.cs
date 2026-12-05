using System.ComponentModel.DataAnnotations;

namespace TravelManagement.Core.Models
{
    /// <summary>
    /// A booking type the organisation defines itself in Business Hub → Booking types:
    /// "Mopa Airport Pickup", "Half Day Sightseeing"… Each one works like one of the built-in
    /// types (<see cref="BaseType"/>), which is what the app's rules use (Full Day hours, rentals,
    /// night charges on pickups / drops); the name is what people see.
    /// </summary>
    public class BookingTypeOption
    {
        [Key]
        public int BookingTypeOptionId { get; set; }

        [MaxLength(60)]
        public string Name { get; set; } = string.Empty;

        /// <summary>Works like this built-in type</summary>
        public BookingType BaseType { get; set; }

        /// <summary>Filled into the booking form when this type is chosen (optional)</summary>
        [MaxLength(200)]
        public string? DefaultFrom { get; set; }
        [MaxLength(200)]
        public string? DefaultTo { get; set; }

        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
        /// <summary>Came from the built-in list (can be renamed or hidden like any other)</summary>
        public bool IsBuiltIn { get; set; }

        public int OrgId { get; set; } = 1;
    }
}
