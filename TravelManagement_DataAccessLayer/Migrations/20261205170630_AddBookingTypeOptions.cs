using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TravelManagement_DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingTypeOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BookingTypeOptionId",
                table: "Bookings",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BookingTypeOptions",
                columns: table => new
                {
                    BookingTypeOptionId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    BaseType = table.Column<int>(type: "integer", nullable: false),
                    DefaultFrom = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DefaultTo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsBuiltIn = table.Column<bool>(type: "boolean", nullable: false),
                    OrgId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingTypeOptions", x => x.BookingTypeOptionId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_BookingTypeOptionId",
                table: "Bookings",
                column: "BookingTypeOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingTypeOptions_OrgId_SortOrder",
                table: "BookingTypeOptions",
                columns: new[] { "OrgId", "SortOrder" });

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_BookingTypeOptions_BookingTypeOptionId",
                table: "Bookings",
                column: "BookingTypeOptionId",
                principalTable: "BookingTypeOptions",
                principalColumn: "BookingTypeOptionId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_BookingTypeOptions_BookingTypeOptionId",
                table: "Bookings");

            migrationBuilder.DropTable(
                name: "BookingTypeOptions");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_BookingTypeOptionId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "BookingTypeOptionId",
                table: "Bookings");
        }
    }
}
