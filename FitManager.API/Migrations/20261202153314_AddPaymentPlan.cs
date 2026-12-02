using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitManager.API.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MembershipPlanId",
                table: "Payments",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_MembershipPlanId",
                table: "Payments",
                column: "MembershipPlanId");

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_MembershipPlans_MembershipPlanId",
                table: "Payments",
                column: "MembershipPlanId",
                principalTable: "MembershipPlans",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_MembershipPlans_MembershipPlanId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_MembershipPlanId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "MembershipPlanId",
                table: "Payments");
        }
    }
}
