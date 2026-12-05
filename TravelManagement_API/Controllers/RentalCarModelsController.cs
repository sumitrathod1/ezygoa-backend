using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TravelManagement.Core.Common;
using TravelManagement.Core.Models;
using TravelManagement.DataAccessLayer.Entities;

namespace TravelManagement.API.Controllers
{
    /// <summary>
    /// Business Hub → Rent-a-car models: the cars the organisation rents out ("Thar
    /// Convertible", "Swift Automatic"), owned or arranged from partners, with their price.
    /// </summary>
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("api")]
    public class RentalCarModelsController : ApiControllerBase
    {
        private readonly AppDbContext _db;
        private readonly TenantContext _tenant;

        public RentalCarModelsController(AppDbContext db, TenantContext tenant)
        {
            _db = db;
            _tenant = tenant;
        }

        private int Org => _tenant.WriteOrgId;

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] bool includeInactive = false)
        {
            var models = await _db.RentalCarModels.AsNoTracking()
                .Where(m => m.OrgId == Org && (includeInactive || m.IsActive))
                .OrderBy(m => m.SortOrder).ThenBy(m => m.Name).ThenBy(m => m.Variant)
                .ToListAsync();
            var ids = models.Select(m => m.RentalCarModelId).ToList();
            var cars = await _db.Vehicles.AsNoTracking()
                .Where(v => v.OrgId == Org && v.RentalCarModelId != null && ids.Contains(v.RentalCarModelId.Value))
                .Select(v => new { v.VehicleId, v.VehicleName, v.VehicleNumber, ModelId = v.RentalCarModelId!.Value })
                .ToListAsync();
            var used = await _db.Bookings.AsNoTracking()
                .Where(b => b.OrgId == Org && b.RentalCarModelId != null && ids.Contains(b.RentalCarModelId.Value))
                .GroupBy(b => b.RentalCarModelId!.Value)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            return ApiOk(models.Select(m => Shape(m,
                cars.Where(c => c.ModelId == m.RentalCarModelId).Select(c => new OwnCar(c.VehicleId, c.VehicleName, c.VehicleNumber)).ToList(),
                used.GetValueOrDefault(m.RentalCarModelId))));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] RentalCarModelDTO dto)
        {
            var error = await ValidateAsync(dto, null);
            if (error != null) return ApiBadRequest(error);
            var m = new RentalCarModel { OrgId = Org };
            Apply(m, dto);
            m.SortOrder = dto.SortOrder ?? (await _db.RentalCarModels.Where(x => x.OrgId == Org).MaxAsync(x => (int?)x.SortOrder) ?? 0) + 1;
            _db.RentalCarModels.Add(m);
            await _db.SaveChangesAsync();
            await SetOwnCarsAsync(m.RentalCarModelId, dto.VehicleIds);
            return ApiCreated(Shape(m, new List<OwnCar>(), 0), $"{m.DisplayName} added");
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] RentalCarModelDTO dto)
        {
            var m = await _db.RentalCarModels.FirstOrDefaultAsync(x => x.RentalCarModelId == id && x.OrgId == Org);
            if (m == null) return ApiNotFound("Car model not found");
            var error = await ValidateAsync(dto, id);
            if (error != null) return ApiBadRequest(error);
            Apply(m, dto);
            if (dto.SortOrder.HasValue) m.SortOrder = dto.SortOrder.Value;
            if (dto.IsActive.HasValue) m.IsActive = dto.IsActive.Value;
            await _db.SaveChangesAsync();
            if (dto.VehicleIds != null) await SetOwnCarsAsync(id, dto.VehicleIds);
            return ApiOk(Shape(m, new List<OwnCar>(), 0), "Saved");
        }

        /// <summary>Removes a model nobody has booked; one with bookings is hidden instead (history keeps its name).</summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var m = await _db.RentalCarModels.FirstOrDefaultAsync(x => x.RentalCarModelId == id && x.OrgId == Org);
            if (m == null) return ApiNotFound("Car model not found");
            var used = await _db.Bookings.AnyAsync(b => b.RentalCarModelId == id);
            await SetOwnCarsAsync(id, new List<int>());
            if (used)
            {
                m.IsActive = false;
                await _db.SaveChangesAsync();
                return ApiOk(new { hidden = true }, $"{m.DisplayName} has bookings, so it was hidden instead of deleted");
            }
            _db.RentalCarModels.Remove(m);
            await _db.SaveChangesAsync();
            return ApiOk(new { hidden = false }, $"{m.DisplayName} deleted");
        }

        private async Task<string?> ValidateAsync(RentalCarModelDTO? dto, int? id)
        {
            if (dto is null || string.IsNullOrWhiteSpace(dto.Name)) return "Enter the car name, e.g. Thar.";
            if (dto.Name.Trim().Length > 60 || (dto.Variant?.Trim().Length ?? 0) > 40) return "Name or variant is too long.";
            if (dto.PricePerDay < 0 || dto.SecurityDeposit < 0 || dto.ExtraKmRate < 0 || dto.KmPerDay < 0 || dto.Seats < 0)
                return "Amounts cannot be negative.";
            var name = dto.Name.Trim().ToLower();
            var variant = (dto.Variant ?? "").Trim().ToLower();
            var dup = await _db.RentalCarModels.AnyAsync(m => m.OrgId == Org && m.RentalCarModelId != id
                && m.Name.ToLower() == name && (m.Variant ?? "").ToLower() == variant);
            return dup ? "This car model is already in the list." : null;
        }

        private static void Apply(RentalCarModel m, RentalCarModelDTO dto)
        {
            m.Name = dto.Name.Trim();
            m.Variant = string.IsNullOrWhiteSpace(dto.Variant) ? null : dto.Variant.Trim();
            m.Seats = dto.Seats > 0 ? dto.Seats : null;
            m.PricePerDay = dto.PricePerDay;
            m.SecurityDeposit = dto.SecurityDeposit;
            m.KmPerDay = dto.KmPerDay > 0 ? dto.KmPerDay : null;
            m.ExtraKmRate = dto.ExtraKmRate > 0 ? dto.ExtraKmRate : null;
        }

        /// <summary>Which of our own cars are this model (only our own, never a placeholder's org).</summary>
        private async Task SetOwnCarsAsync(int modelId, List<int>? vehicleIds)
        {
            if (vehicleIds == null) return;
            var current = await _db.Vehicles.Where(v => v.OrgId == Org && v.RentalCarModelId == modelId).ToListAsync();
            foreach (var v in current.Where(v => !vehicleIds.Contains(v.VehicleId))) v.RentalCarModelId = null;
            var add = await _db.Vehicles.Where(v => v.OrgId == Org && vehicleIds.Contains(v.VehicleId)).ToListAsync();
            foreach (var v in add) v.RentalCarModelId = modelId;
            await _db.SaveChangesAsync();
        }

        private record OwnCar(int VehicleId, string? VehicleName, string? VehicleNumber);

        private static object Shape(RentalCarModel m, List<OwnCar> cars, int bookings) => new
        {
            m.RentalCarModelId, m.Name, m.Variant, m.DisplayName, m.Seats,
            m.PricePerDay, m.SecurityDeposit, m.KmPerDay, m.ExtraKmRate, m.IsActive, m.SortOrder,
            OwnCars = cars, Bookings = bookings,
        };
    }

    public class RentalCarModelDTO
    {
        public string Name { get; set; } = string.Empty;
        public string? Variant { get; set; }
        public int? Seats { get; set; }
        public decimal PricePerDay { get; set; }
        public decimal SecurityDeposit { get; set; }
        public int? KmPerDay { get; set; }
        public decimal? ExtraKmRate { get; set; }
        public bool? IsActive { get; set; }
        public int? SortOrder { get; set; }
        /// <summary>Our own cars that are this model (null = leave as they are)</summary>
        public List<int>? VehicleIds { get; set; }
    }
}
