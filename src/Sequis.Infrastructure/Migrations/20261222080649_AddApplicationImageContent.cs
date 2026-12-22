using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sequis.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationImageContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "content",
                table: "application_images",
                type: "bytea",
                nullable: false,
                defaultValue: new byte[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "content",
                table: "application_images");
        }
    }
}
