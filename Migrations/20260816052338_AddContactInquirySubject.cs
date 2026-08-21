using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KeervaBotonics.API.Migrations
{
    /// <inheritdoc />
    public partial class AddContactInquirySubject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Subject",
                table: "ContactInquiries",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Subject",
                table: "ContactInquiries");
        }
    }
}
