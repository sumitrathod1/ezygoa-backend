using System.ComponentModel.DataAnnotations;

namespace TravelManagement.Core.Models
{
    /// <summary>
    /// A car the organisation rents out — owned or arranged from a partner — e.g. "Thar
    /// Convertible", "Swift Automatic". Carries the rent-a-car price; the rental form picks a
    /// model first and decides later whose car it will be.
    /// </summary>
    public class RentalCarModel
    {
        [Key]
        public int RentalCarModelId { get; set; }

        /// <summary>"Thar", "Baleno", "Swift"</summary>
        [MaxLength(60)]
        public string Name { get; set; } = string.Empty;

        /// <summary>"Automatic", "Manual", "Convertible" — optional</summary>
        [MaxLength(40)]
        public string? Variant { get; set; }

        public int? Seats { get; set; }

        public decimal PricePerDay { get; set; }
        public decimal SecurityDeposit { get; set; }
        public int? KmPerDay { get; set; }
        public decimal? ExtraKmRate { get; set; }

        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }

        public int OrgId { get; set; } = 1;

        /// <summary>"Thar Convertible"</summary>
        public string DisplayName => string.IsNullOrWhiteSpace(Variant) ? Name : $"{Name} {Variant}";
    }
}
