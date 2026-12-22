using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sequis.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationImageFileSize : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "file_size",
                table: "application_images",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "file_size",
                table: "application_images");
        }
    }
}
