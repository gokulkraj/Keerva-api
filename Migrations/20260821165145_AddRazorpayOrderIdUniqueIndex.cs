using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KeervaBotonics.API.Migrations
{
    /// <inheritdoc />
    public partial class AddRazorpayOrderIdUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Orders_RazorpayOrderId",
                table: "Orders",
                column: "RazorpayOrderId",
                unique: true,
                filter: "[RazorpayOrderId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_RazorpayOrderId",
                table: "Orders");
        }
    }
}
