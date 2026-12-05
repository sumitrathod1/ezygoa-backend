using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TravelManagement_DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddRentalCarModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RentalCarModelId",
                table: "Vehicles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RentalCarModelId",
                table: "Bookings",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RentalCarModels",
                columns: table => new
                {
                    RentalCarModelId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Variant = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Seats = table.Column<int>(type: "integer", nullable: true),
                    PricePerDay = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SecurityDeposit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    KmPerDay = table.Column<int>(type: "integer", nullable: true),
                    ExtraKmRate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    OrgId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RentalCarModels", x => x.RentalCarModelId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_RentalCarModelId",
                table: "Bookings",
                column: "RentalCarModelId");

            migrationBuilder.CreateIndex(
                name: "IX_RentalCarModels_OrgId_Name_Variant",
                table: "RentalCarModels",
                columns: new[] { "OrgId", "Name", "Variant" });

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_RentalCarModels_RentalCarModelId",
                table: "Bookings",
                column: "RentalCarModelId",
                principalTable: "RentalCarModels",
                principalColumn: "RentalCarModelId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.Sql(ConvertExistingSql);
        }

        /// <summary>
        /// Existing rent-a-car set-up becomes models, once: every "RENTAL-…" placeholder car
        /// and every vehicle with a rental rate gives a model (one per organisation and name,
        /// with its price), the vehicles are linked to it, and their past rentals remember it.
        /// Nothing is deleted.
        /// </summary>
        public const string ConvertExistingSql = @"
INSERT INTO ""RentalCarModels"" (""Name"", ""Variant"", ""Seats"", ""PricePerDay"", ""SecurityDeposit"", ""KmPerDay"", ""ExtraKmRate"", ""IsActive"", ""SortOrder"", ""OrgId"")
SELECT DISTINCT ON (v.""OrgId"", lower(btrim(v.""VehicleName"")))
       left(btrim(v.""VehicleName""), 60), NULL, NULLIF(v.""Seatingcapacity"", 0),
       COALESCE(r.""PricePerDay"", 0), COALESCE(r.""SecurityDeposit"", 0), r.""KmPerDay"", r.""ExtraKmRate"", true, 0, v.""OrgId""
FROM ""Vehicles"" v
LEFT JOIN ""RentalRates"" r ON r.""VehicleId"" = v.""VehicleId"" AND r.""IsActive""
WHERE (v.""VehicleNumber"" ILIKE 'RENTAL-%' OR r.""RentalRateId"" IS NOT NULL)
  AND btrim(COALESCE(v.""VehicleName"", '')) <> ''
  AND NOT EXISTS (SELECT 1 FROM ""RentalCarModels"" x
                  WHERE x.""OrgId"" = v.""OrgId"" AND lower(x.""Name"") = lower(left(btrim(v.""VehicleName""), 60)))
ORDER BY v.""OrgId"", lower(btrim(v.""VehicleName"")), r.""PricePerDay"" DESC NULLS LAST;

UPDATE ""Vehicles"" v SET ""RentalCarModelId"" = m.""RentalCarModelId""
FROM ""RentalCarModels"" m
WHERE m.""OrgId"" = v.""OrgId"" AND lower(m.""Name"") = lower(left(btrim(v.""VehicleName""), 60))
  AND (v.""VehicleNumber"" ILIKE 'RENTAL-%'
       OR EXISTS (SELECT 1 FROM ""RentalRates"" r WHERE r.""VehicleId"" = v.""VehicleId"" AND r.""IsActive""));

-- 7 = SelfDriveRental
UPDATE ""Bookings"" b SET ""RentalCarModelId"" = v.""RentalCarModelId""
FROM ""Vehicles"" v
WHERE v.""VehicleId"" = b.""VehicleId"" AND b.""BookingType"" = 7
  AND v.""RentalCarModelId"" IS NOT NULL AND b.""RentalCarModelId"" IS NULL;
";

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_RentalCarModels_RentalCarModelId",
                table: "Bookings");

            migrationBuilder.DropTable(
                name: "RentalCarModels");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_RentalCarModelId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "RentalCarModelId",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "RentalCarModelId",
                table: "Bookings");
        }
    }
}
