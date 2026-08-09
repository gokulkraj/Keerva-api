using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KeervaBotonics.API.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderTrackingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add columns with existence checks to prevent duplicate column errors
            migrationBuilder.Sql(@"
                IF COL_LENGTH('Orders', 'CancelReason') IS NULL
                BEGIN
                    ALTER TABLE [Orders] ADD [CancelReason] NVARCHAR(MAX) NULL;
                END
            ");

            migrationBuilder.Sql(@"
                IF COL_LENGTH('Orders', 'Courier') IS NULL
                BEGIN
                    ALTER TABLE [Orders] ADD [Courier] NVARCHAR(MAX) NULL;
                END
            ");

            migrationBuilder.Sql(@"
                IF COL_LENGTH('Orders', 'DeliveredAt') IS NULL
                BEGIN
                    ALTER TABLE [Orders] ADD [DeliveredAt] DATETIME2 NULL;
                END
            ");

            migrationBuilder.Sql(@"
                IF COL_LENGTH('Orders', 'DeliveredByUserId') IS NULL
                BEGIN
                    ALTER TABLE [Orders] ADD [DeliveredByUserId] INT NULL;
                END
            ");

            migrationBuilder.Sql(@"
                IF COL_LENGTH('Orders', 'DeliveryProofNote') IS NULL
                BEGIN
                    ALTER TABLE [Orders] ADD [DeliveryProofNote] NVARCHAR(MAX) NULL;
                END
            ");

            migrationBuilder.Sql(@"
                IF COL_LENGTH('Orders', 'TrackingNumber') IS NULL
                BEGIN
                    ALTER TABLE [Orders] ADD [TrackingNumber] NVARCHAR(MAX) NULL;
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancelReason",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Courier",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveredAt",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveredByUserId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryProofNote",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TrackingNumber",
                table: "Orders");
        }
    }
}
