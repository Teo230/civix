using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Civix.Migrators.PostgreSQL.Migrations
{
    /// <inheritdoc />
    public partial class ProfileDisplayName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisplayName",
                table: "Accounts",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisplayName",
                table: "Accounts");
        }
    }
}
