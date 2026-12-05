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
    /// Business Hub → Booking types: the organisation's own list ("Mopa Airport Pickup",
    /// "Half Day Sightseeing"…). Each type works like a built-in one. The first time an
    /// organisation opens the list it starts with the built-in types.
    /// </summary>
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    [EnableRateLimiting("api")]
    public class BookingTypesController : ApiControllerBase
    {
        private readonly AppDbContext _db;
        private readonly TenantContext _tenant;

        public BookingTypesController(AppDbContext db, TenantContext tenant)
        {
            _db = db;
            _tenant = tenant;
        }

        private int Org => _tenant.WriteOrgId;

        /// <summary>Built-in types offered as "works like", in the order shown, with the starting list's names</summary>
        public static readonly (BookingType Type, string Name)[] Starting =
        {
            (BookingType.AirportPickup, "Airport Pickup"),
            (BookingType.AirportDrop, "Airport Drop"),
            (BookingType.RailwayStation, "Railway Station"),
            (BookingType.NorthGoaSightseeing, "North Goa Sightseeing"),
            (BookingType.SouthGoaSightseeing, "South Goa Sightseeing"),
            (BookingType.DudhsagarTour, "Dudhsagar Tour"),
            (BookingType.SightSeeing, "Sightseeing"),
            (BookingType.FullDay, "Full Day"),
            (BookingType.Shuttle, "Shuttle"),
            (BookingType.SelfDriveRental, "Self-Drive Rental"),
            (BookingType.Notspecified, "Other"),
        };

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] bool includeInactive = false)
        {
            await EnsureStartingListAsync();
            var options = await _db.BookingTypeOptions.AsNoTracking()
                .Where(o => o.OrgId == Org && (includeInactive || o.IsActive))
                .OrderBy(o => o.SortOrder).ThenBy(o => o.Name)
                .ToListAsync();
            var ids = options.Select(o => o.BookingTypeOptionId).ToList();
            var used = await _db.Bookings.AsNoTracking()
                .Where(b => b.OrgId == Org && b.BookingTypeOptionId != null && ids.Contains(b.BookingTypeOptionId.Value))
                .GroupBy(b => b.BookingTypeOptionId!.Value)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);
            return ApiOk(options.Select(o => Shape(o, used.GetValueOrDefault(o.BookingTypeOptionId))));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] BookingTypeOptionDTO dto)
        {
            await EnsureStartingListAsync();
            var error = await ValidateAsync(dto, null);
            if (error != null) return ApiBadRequest(error);
            var o = new BookingTypeOption { OrgId = Org };
            Apply(o, dto!);
            o.SortOrder = (await _db.BookingTypeOptions.Where(x => x.OrgId == Org).MaxAsync(x => (int?)x.SortOrder) ?? 0) + 1;
            _db.BookingTypeOptions.Add(o);
            await _db.SaveChangesAsync();
            return ApiCreated(Shape(o, 0), $"{o.Name} added");
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] BookingTypeOptionDTO dto)
        {
            var o = await _db.BookingTypeOptions.FirstOrDefaultAsync(x => x.BookingTypeOptionId == id && x.OrgId == Org);
            if (o == null) return ApiNotFound("Booking type not found");
            var error = await ValidateAsync(dto, id);
            if (error != null) return ApiBadRequest(error);

            // What a type works like decides how its bookings behave: it can't change once used
            if (dto!.BaseType != o.BaseType.ToString()
                && await _db.Bookings.AnyAsync(b => b.BookingTypeOptionId == id))
                return ApiBadRequest("This type already has bookings, so what it works like can't change. Add a new type instead.");

            Apply(o, dto);
            if (dto.IsActive.HasValue) o.IsActive = dto.IsActive.Value;
            await _db.SaveChangesAsync();
            return ApiOk(Shape(o, 0), "Saved");
        }

        /// <summary>New order of the list (ids, top first)</summary>
        [HttpPut("order")]
        public async Task<IActionResult> Reorder([FromBody] List<int> ids)
        {
            if (ids == null || ids.Count == 0) return ApiBadRequest("Nothing to reorder");
            var options = await _db.BookingTypeOptions.Where(o => o.OrgId == Org).ToListAsync();
            var i = 0;
            foreach (var id in ids)
            {
                var o = options.FirstOrDefault(x => x.BookingTypeOptionId == id);
                if (o != null) o.SortOrder = ++i;
            }
            foreach (var o in options.Where(x => !ids.Contains(x.BookingTypeOptionId))) o.SortOrder = ++i;
            await _db.SaveChangesAsync();
            return ApiOk<object>(null, "Order saved");
        }

        /// <summary>Removes a type nobody has booked; one with bookings is hidden instead (history keeps its name).</summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var o = await _db.BookingTypeOptions.FirstOrDefaultAsync(x => x.BookingTypeOptionId == id && x.OrgId == Org);
            if (o == null) return ApiNotFound("Booking type not found");
            if (await _db.Bookings.AnyAsync(b => b.BookingTypeOptionId == id))
            {
                o.IsActive = false;
                await _db.SaveChangesAsync();
                return ApiOk(new { hidden = true }, $"{o.Name} has bookings, so it was hidden instead of deleted");
            }
            _db.BookingTypeOptions.Remove(o);
            await _db.SaveChangesAsync();
            return ApiOk(new { hidden = false }, $"{o.Name} deleted");
        }

        private async Task EnsureStartingListAsync()
        {
            if (await _db.BookingTypeOptions.AnyAsync(o => o.OrgId == Org)) return;
            var i = 0;
            foreach (var (type, name) in Starting)
                _db.BookingTypeOptions.Add(new BookingTypeOption { OrgId = Org, Name = name, BaseType = type, IsBuiltIn = true, SortOrder = ++i });
            await _db.SaveChangesAsync();
        }

        private async Task<string?> ValidateAsync(BookingTypeOptionDTO? dto, int? id)
        {
            if (dto is null || string.IsNullOrWhiteSpace(dto.Name)) return "Enter the type name, e.g. Mopa Airport Pickup.";
            if (dto.Name.Trim().Length > 60) return "The name is too long (60 letters at most).";
            if (!Enum.TryParse<BookingType>(dto.BaseType, out var t) || !Enum.IsDefined(t)) return "Choose what this type works like.";
            if ((dto.DefaultFrom?.Length ?? 0) > 200 || (dto.DefaultTo?.Length ?? 0) > 200) return "The default place is too long.";
            var name = dto.Name.Trim().ToLower();
            var dup = await _db.BookingTypeOptions.AnyAsync(o => o.OrgId == Org && o.BookingTypeOptionId != id && o.Name.ToLower() == name);
            return dup ? "There is already a type with this name." : null;
        }

        private static void Apply(BookingTypeOption o, BookingTypeOptionDTO dto)
        {
            o.Name = dto.Name.Trim();
            o.BaseType = Enum.Parse<BookingType>(dto.BaseType);
            o.DefaultFrom = string.IsNullOrWhiteSpace(dto.DefaultFrom) ? null : dto.DefaultFrom.Trim();
            o.DefaultTo = string.IsNullOrWhiteSpace(dto.DefaultTo) ? null : dto.DefaultTo.Trim();
        }

        private static object Shape(BookingTypeOption o, int bookings) => new
        {
            o.BookingTypeOptionId, o.Name,
            BaseType = o.BaseType.ToString(),
            WorksLike = Starting.FirstOrDefault(s => s.Type == o.BaseType).Name ?? BookingLabels.TypeName(o.BaseType),
            o.DefaultFrom, o.DefaultTo, o.IsActive, o.SortOrder, o.IsBuiltIn,
            Bookings = bookings,
        };
    }

    public class BookingTypeOptionDTO
    {
        public string Name { get; set; } = string.Empty;
        /// <summary>Built-in type it works like, e.g. "AirportPickup"</summary>
        public string BaseType { get; set; } = "Notspecified";
        public string? DefaultFrom { get; set; }
        public string? DefaultTo { get; set; }
        public bool? IsActive { get; set; }
    }
}
