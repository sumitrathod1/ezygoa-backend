using System.ComponentModel.DataAnnotations;

namespace TravelManagement.Core.Models
{
    public enum VechileType
    {
        HatchBack,
        Sedan,
        Suv,
        TT17Seater,
        TT20Seater,
        Bus30Seater,
        Bus40Seater,
        Bus60Seater,
        Notspecified
    }

    public class Vehicle
    {
        [Key]
        public int VehicleId { get; set; }
        public string? VehicleName { get; set; }
        public string? VehicleNumber { get; set; }
        public VechileType VehicleType { get; set; }
        public DateOnly RegistrationDate { get; set; }
        public double VehicleAge { get; set; }
        public int Seatingcapacity { get; set; }
        public bool HasEMI { get; set; } = false;
        public decimal EMIAmount { get; set; } = 0;
        public int EMIDay { get; set; } = 1;
        public DateOnly? EMIStartDate { get; set; }
        public DateOnly? EMIEndDate { get; set; }
        public string? EMILender { get; set; }
        public int TotalEMIs { get; set; } = 0;
        public int PaidEMIs { get; set; } = 0;

        /// <summary>Row of the invoice "extra hour / km" table this car is charged by (e.g. "Ertiga").</summary>
        public string? RateCategory { get; set; }

        /// <summary>Which rent-a-car model this car is (so picking the model suggests it). Optional.</summary>
        public int? RentalCarModelId { get; set; }

        // Multi-tenancy
        public int OrgId { get; set; } = 1;
    }
}