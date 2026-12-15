using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Loom.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RelaxSlotSemesterCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "slot_semester_check",
                schema: "home",
                table: "slot");

            migrationBuilder.AddCheckConstraint(
                name: "slot_semester_check",
                schema: "home",
                table: "slot",
                sql: "semester >= 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "slot_semester_check",
                schema: "home",
                table: "slot");

            migrationBuilder.AddCheckConstraint(
                name: "slot_semester_check",
                schema: "home",
                table: "slot",
                sql: "semester >= 1 AND semester <= 4");
        }
    }
}
