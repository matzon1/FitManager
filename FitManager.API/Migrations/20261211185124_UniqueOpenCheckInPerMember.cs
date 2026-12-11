using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitManager.API.Migrations
{
    /// <inheritdoc />
    public partial class UniqueOpenCheckInPerMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceLogs_MemberId",
                table: "AttendanceLogs");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceLogs_MemberId",
                table: "AttendanceLogs",
                column: "MemberId",
                unique: true,
                filter: "\"CheckOutTime\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceLogs_MemberId",
                table: "AttendanceLogs");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceLogs_MemberId",
                table: "AttendanceLogs",
                column: "MemberId");
        }
    }
}
