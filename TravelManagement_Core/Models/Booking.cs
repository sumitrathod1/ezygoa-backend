using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TravelManagement.Core.Models
{
    public enum BookingType
    {
        FullDay,          // 0
        SightSeeing,      // 1
        Shuttle,          // 2
        AirportDrop,      // 3
        RailwayStation,   // 4
        Notspecified,     // 5
        AirportPickup,    // 6
        SelfDriveRental,  // 7 — do NOT insert above this; existing rows depend on 0-6
        NorthGoaSightseeing, // 8 — always add new types at the END (stored as numbers)
        SouthGoaSightseeing, // 9
        DudhsagarTour,       // 10
    }

    public enum Status
    {
        Completed,
        Canceled,
        Assigned,
        Pending
    }

    public enum Payment
    {
        Admin,
        ExternalEmployee
    }

    public class Booking
    {
        [Key]
        public int BookingId { get; set; }
        public DateOnly travelDate { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
        public int? VehicleId { get; set; }
        public Vehicle? Vehicle { get; set; }
        public int? Userid { get; set; }
        public User? user { get; set; }
        public BookingType BookingType { get; set; }
        public TimeOnly? Traveltime { get; set; }
        public Status Status { get; set; }
        public decimal Amount { get; set; }
        public int Pax { get; set; }
        public bool Assigned { get; set; }
        public int CustomerID { get; set; }
        public Customers? Customer { get; set; }
        public int? ExternalEmployeeId { get; set; }
        public ExternalEmployee? ExternalEmployee { get; set; }
        public Payment Payment { get; set; }
        public int? TravelAgentId { get; set; }
        public TravelAgent? TravelAgent { get; set; }
        public ICollection<Payment>? Payments { get; set; }
        public bool isValidAssignment => (Userid != null) ^ (ExternalEmployeeId != null);

        // Multi-tenancy
        public int OrgId { get; set; } = 1;

        // Audit: who created this booking
        public int? CreatedByUserId { get; set; }
        public User? CreatedBy      { get; set; }

        // Self-drive rentals: completion is triggered by ReturnDate (handled in AUTO-01 n8n workflow)
        public DateOnly? ReturnDate { get; set; }

        /// <summary>
        /// Sightseeing / full day that ends somewhere other than back at the hotel —
        /// "North Goa Sightseeing + drop at Mopa Airport". Null = returns as usual.
        /// </summary>
        public string? EndDrop { get; set; }

        /// <summary>Tour that starts with a pickup — "Mopa Airport pickup + Dudhsagar Tour". Null = from the hotel.</summary>
        public string? StartPickup { get; set; }

        /// <summary>Full Day package: 8 (8 hr / 80 km) or 12 (12 hr / 120 km). Null for other types.</summary>
        public int? FullDayHours { get; set; }

        // Self-drive rentals: time the car comes back, and the refundable deposit taken
        public TimeOnly? ReturnTime { get; set; }
        public decimal? SecurityDeposit { get; set; }

        // Multi-day package / visit this booking belongs to (null = standalone booking)
        public int? TripId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public Trip? Trip { get; set; }

        /// <summary>
        /// Anything special about this trip: "Half day — only Dolphin trip, Aguada, Calangute",
        /// "Child seat". Shown to the team and the driver; on the invoice only when NotesOnInvoice.
        /// </summary>
        [System.ComponentModel.DataAnnotations.MaxLength(500)]
        public string? Notes { get; set; }
        public bool NotesOnInvoice { get; set; }

        /// <summary>The organisation's own booking type ("Mopa Airport Pickup"); BookingType is what it works like.</summary>
        public int? BookingTypeOptionId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public BookingTypeOption? BookingTypeOption { get; set; }

        /// <summary>Self-drive rentals: the car model rented ("Thar Convertible"), whoever's car it is.</summary>
        public int? RentalCarModelId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public RentalCarModel? RentalCarModel { get; set; }

        /// <summary>Optional flight / train number for airport and station pickups / drops.</summary>
        [System.ComponentModel.DataAnnotations.MaxLength(30)]
        public string? FlightNo { get; set; }

        // Set when the booking was handed over from a linked organisation
        public int? TransferredFromOrgId { get; set; }
        public DateTime? TransferredAt { get; set; }
    }
}