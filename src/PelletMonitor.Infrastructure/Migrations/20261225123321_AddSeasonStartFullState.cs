using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PelletMonitor.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSeasonStartFullState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsHopperFull",
                table: "RefillEntries",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                "UPDATE RefillEntries SET IsHopperFull = 1 WHERE Type = 0 AND InitialQuantityKg = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsHopperFull",
                table: "RefillEntries");
        }
    }
}
