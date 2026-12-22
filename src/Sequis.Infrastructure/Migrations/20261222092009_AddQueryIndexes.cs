using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sequis.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddQueryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "CREATE INDEX ix_users_user_name_lower ON users (lower(user_name));");

            migrationBuilder.DropIndex(
                name: "ix_refresh_tokens_user_id",
                table: "refresh_tokens");

            migrationBuilder.DropIndex(
                name: "ix_application_images_application_id",
                table: "application_images");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_user_id_revoked_at",
                table: "refresh_tokens",
                columns: new[] { "user_id", "revoked_at" });

            migrationBuilder.CreateIndex(
                name: "ix_insurance_applications_active_created_at_id",
                table: "insurance_applications",
                columns: new[] { "created_at", "id" },
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_insurance_applications_active_status_created_at_id",
                table: "insurance_applications",
                columns: new[] { "status", "created_at", "id" },
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_application_images_application_id_created_at_id",
                table: "application_images",
                columns: new[] { "application_id", "created_at", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_users_user_name_lower;");

            migrationBuilder.DropIndex(
                name: "ix_refresh_tokens_user_id_revoked_at",
                table: "refresh_tokens");

            migrationBuilder.DropIndex(
                name: "ix_insurance_applications_active_created_at_id",
                table: "insurance_applications");

            migrationBuilder.DropIndex(
                name: "ix_insurance_applications_active_status_created_at_id",
                table: "insurance_applications");

            migrationBuilder.DropIndex(
                name: "ix_application_images_application_id_created_at_id",
                table: "application_images");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_user_id",
                table: "refresh_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_application_images_application_id",
                table: "application_images",
                column: "application_id");
        }
    }
}
