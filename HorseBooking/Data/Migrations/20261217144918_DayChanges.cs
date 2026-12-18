using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HorseBooking.Data.Migrations
{
    /// <inheritdoc />
    public partial class DayChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Cancellations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FixedBookingId = table.Column<int>(type: "INTEGER", nullable: false),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cancellations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cancellations_FixedBookings_FixedBookingId",
                        column: x => x.FixedBookingId,
                        principalTable: "FixedBookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SingleBookings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    HorseId = table.Column<int>(type: "INTEGER", nullable: false),
                    RiderId = table.Column<int>(type: "INTEGER", nullable: false),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    StartHour = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SingleBookings", x => x.Id);
                    table.CheckConstraint("CK_SingleBookings_StartHour", "StartHour BETWEEN 15 AND 19");
                    table.ForeignKey(
                        name: "FK_SingleBookings_Horses_HorseId",
                        column: x => x.HorseId,
                        principalTable: "Horses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SingleBookings_Riders_RiderId",
                        column: x => x.RiderId,
                        principalTable: "Riders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cancellations_FixedBookingId_Date",
                table: "Cancellations",
                columns: new[] { "FixedBookingId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SingleBookings_Date_StartHour_HorseId",
                table: "SingleBookings",
                columns: new[] { "Date", "StartHour", "HorseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SingleBookings_Date_StartHour_RiderId",
                table: "SingleBookings",
                columns: new[] { "Date", "StartHour", "RiderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SingleBookings_HorseId",
                table: "SingleBookings",
                column: "HorseId");

            migrationBuilder.CreateIndex(
                name: "IX_SingleBookings_RiderId",
                table: "SingleBookings",
                column: "RiderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Cancellations");

            migrationBuilder.DropTable(
                name: "SingleBookings");
        }
    }
}
