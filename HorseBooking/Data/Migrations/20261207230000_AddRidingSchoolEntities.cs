using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HorseBooking.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRidingSchoolEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Horses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Horses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Riders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PhoneNumber = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Riders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FixedBookings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    HorseId = table.Column<int>(type: "INTEGER", nullable: false),
                    RiderId = table.Column<int>(type: "INTEGER", nullable: false),
                    DayOfWeek = table.Column<int>(type: "INTEGER", nullable: false),
                    StartHour = table.Column<int>(type: "INTEGER", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixedBookings", x => x.Id);
                    table.CheckConstraint("CK_FixedBookings_DateRange", "EndDate IS NULL OR EndDate > StartDate");
                    table.CheckConstraint("CK_FixedBookings_DayOfWeek", "DayOfWeek BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_FixedBookings_StartHour", "StartHour BETWEEN 15 AND 19");
                    table.ForeignKey(
                        name: "FK_FixedBookings_Horses_HorseId",
                        column: x => x.HorseId,
                        principalTable: "Horses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FixedBookings_Riders_RiderId",
                        column: x => x.RiderId,
                        principalTable: "Riders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FixedBookings_DayOfWeek_StartHour_HorseId",
                table: "FixedBookings",
                columns: new[] { "DayOfWeek", "StartHour", "HorseId" });

            migrationBuilder.CreateIndex(
                name: "IX_FixedBookings_DayOfWeek_StartHour_RiderId",
                table: "FixedBookings",
                columns: new[] { "DayOfWeek", "StartHour", "RiderId" });

            migrationBuilder.CreateIndex(
                name: "IX_FixedBookings_HorseId",
                table: "FixedBookings",
                column: "HorseId");

            migrationBuilder.CreateIndex(
                name: "IX_FixedBookings_RiderId",
                table: "FixedBookings",
                column: "RiderId");

            migrationBuilder.CreateIndex(
                name: "IX_Horses_Name",
                table: "Horses",
                column: "Name",
                unique: true);

            migrationBuilder.Sql("""
                CREATE TRIGGER TR_FixedBookings_NoHorseOverlap_Insert
                BEFORE INSERT ON FixedBookings
                BEGIN
                    SELECT RAISE(ABORT, 'BookingConflict:horse')
                    WHERE EXISTS (
                        SELECT 1 FROM FixedBookings AS existing
                        WHERE existing.DayOfWeek = NEW.DayOfWeek
                          AND existing.StartHour = NEW.StartHour
                          AND existing.HorseId = NEW.HorseId
                          AND (existing.EndDate IS NULL OR date(MAX(existing.StartDate, NEW.StartDate), '+' || ((NEW.DayOfWeek - CAST(strftime('%w', MAX(existing.StartDate, NEW.StartDate)) AS INTEGER) + 7) % 7) || ' days') < existing.EndDate)
                          AND (NEW.EndDate IS NULL OR date(MAX(existing.StartDate, NEW.StartDate), '+' || ((NEW.DayOfWeek - CAST(strftime('%w', MAX(existing.StartDate, NEW.StartDate)) AS INTEGER) + 7) % 7) || ' days') < NEW.EndDate)
                    );
                END;

                CREATE TRIGGER TR_FixedBookings_NoRiderOverlap_Insert
                BEFORE INSERT ON FixedBookings
                BEGIN
                    SELECT RAISE(ABORT, 'BookingConflict:rider')
                    WHERE EXISTS (
                        SELECT 1 FROM FixedBookings AS existing
                        WHERE existing.DayOfWeek = NEW.DayOfWeek
                          AND existing.StartHour = NEW.StartHour
                          AND existing.RiderId = NEW.RiderId
                          AND (existing.EndDate IS NULL OR date(MAX(existing.StartDate, NEW.StartDate), '+' || ((NEW.DayOfWeek - CAST(strftime('%w', MAX(existing.StartDate, NEW.StartDate)) AS INTEGER) + 7) % 7) || ' days') < existing.EndDate)
                          AND (NEW.EndDate IS NULL OR date(MAX(existing.StartDate, NEW.StartDate), '+' || ((NEW.DayOfWeek - CAST(strftime('%w', MAX(existing.StartDate, NEW.StartDate)) AS INTEGER) + 7) % 7) || ' days') < NEW.EndDate)
                    );
                END;

                CREATE TRIGGER TR_FixedBookings_NoHorseOverlap_Update
                BEFORE UPDATE OF HorseId, RiderId, DayOfWeek, StartHour, StartDate, EndDate ON FixedBookings
                BEGIN
                    SELECT RAISE(ABORT, 'BookingConflict:horse')
                    WHERE EXISTS (
                        SELECT 1 FROM FixedBookings AS existing
                        WHERE existing.Id <> NEW.Id
                          AND existing.DayOfWeek = NEW.DayOfWeek
                          AND existing.StartHour = NEW.StartHour
                          AND existing.HorseId = NEW.HorseId
                          AND (existing.EndDate IS NULL OR date(MAX(existing.StartDate, NEW.StartDate), '+' || ((NEW.DayOfWeek - CAST(strftime('%w', MAX(existing.StartDate, NEW.StartDate)) AS INTEGER) + 7) % 7) || ' days') < existing.EndDate)
                          AND (NEW.EndDate IS NULL OR date(MAX(existing.StartDate, NEW.StartDate), '+' || ((NEW.DayOfWeek - CAST(strftime('%w', MAX(existing.StartDate, NEW.StartDate)) AS INTEGER) + 7) % 7) || ' days') < NEW.EndDate)
                    );

                    SELECT RAISE(ABORT, 'BookingConflict:rider')
                    WHERE EXISTS (
                        SELECT 1 FROM FixedBookings AS existing
                        WHERE existing.Id <> NEW.Id
                          AND existing.DayOfWeek = NEW.DayOfWeek
                          AND existing.StartHour = NEW.StartHour
                          AND existing.RiderId = NEW.RiderId
                          AND (existing.EndDate IS NULL OR date(MAX(existing.StartDate, NEW.StartDate), '+' || ((NEW.DayOfWeek - CAST(strftime('%w', MAX(existing.StartDate, NEW.StartDate)) AS INTEGER) + 7) % 7) || ' days') < existing.EndDate)
                          AND (NEW.EndDate IS NULL OR date(MAX(existing.StartDate, NEW.StartDate), '+' || ((NEW.DayOfWeek - CAST(strftime('%w', MAX(existing.StartDate, NEW.StartDate)) AS INTEGER) + 7) % 7) || ' days') < NEW.EndDate)
                    );
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_FixedBookings_NoHorseOverlap_Update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_FixedBookings_NoRiderOverlap_Insert;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_FixedBookings_NoHorseOverlap_Insert;");
            migrationBuilder.DropTable(
                name: "FixedBookings");

            migrationBuilder.DropTable(
                name: "Horses");

            migrationBuilder.DropTable(
                name: "Riders");
        }
    }
}
