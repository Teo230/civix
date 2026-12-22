using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Civix.Migrators.PostgreSQL.Migrations
{
    /// <inheritdoc />
    public partial class VolunteerAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CanExport",
                table: "Roles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ReadScope",
                table: "Roles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WriteScope",
                table: "Roles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Authority",
                table: "Associations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClientId",
                table: "Associations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumLength",
                table: "Associations",
                type: "integer",
                nullable: false,
                defaultValue: 12);

            migrationBuilder.AddColumn<string>(
                name: "ProtectedSecret",
                table: "Associations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SessionMinutes",
                table: "Associations",
                type: "integer",
                nullable: false,
                defaultValue: 240);

            migrationBuilder.AddColumn<string>(
                name: "CodeHash",
                table: "Accounts",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Disabled",
                table: "Accounts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresUtc",
                table: "Accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalKey",
                table: "Accounts",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Stamp",
                table: "Accounts",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<Guid>(
                name: "VolunteerId",
                table: "Accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AccountRole",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    AdditionalRolesId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountRole", x => new { x.AccountId, x.AdditionalRolesId });
                    table.ForeignKey(
                        name: "FK_AccountRole_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AccountRole_Roles_AdditionalRolesId",
                        column: x => x.AdditionalRolesId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Volunteers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Team = table.Column<string>(type: "text", nullable: false),
                    ProtectedPhone = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Volunteers", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_CodeHash",
                table: "Accounts",
                column: "CodeHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_ExternalKey",
                table: "Accounts",
                column: "ExternalKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_VolunteerId",
                table: "Accounts",
                column: "VolunteerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountRole_AdditionalRolesId",
                table: "AccountRole",
                column: "AdditionalRolesId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Volunteers_VolunteerId",
                table: "Accounts",
                column: "VolunteerId",
                principalTable: "Volunteers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Volunteers_VolunteerId",
                table: "Accounts");

            migrationBuilder.DropTable(
                name: "AccountRole");

            migrationBuilder.DropTable(
                name: "Volunteers");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_CodeHash",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_ExternalKey",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_VolunteerId",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "CanExport",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "ReadScope",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "WriteScope",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "Authority",
                table: "Associations");

            migrationBuilder.DropColumn(
                name: "ClientId",
                table: "Associations");

            migrationBuilder.DropColumn(
                name: "MinimumLength",
                table: "Associations");

            migrationBuilder.DropColumn(
                name: "ProtectedSecret",
                table: "Associations");

            migrationBuilder.DropColumn(
                name: "SessionMinutes",
                table: "Associations");

            migrationBuilder.DropColumn(
                name: "CodeHash",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "Disabled",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "ExpiresUtc",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "ExternalKey",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "Stamp",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "VolunteerId",
                table: "Accounts");
        }
    }
}
