using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sequis.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUpdateAtByApplicationImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "application_images");

            migrationBuilder.DropColumn(
                name: "updated_by",
                table: "application_images");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "application_images",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                table: "application_images",
                type: "uuid",
                nullable: true);
        }
    }
}
