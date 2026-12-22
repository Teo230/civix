using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Civix.Migrators.PostgreSQL.Migrations
{
    /// <inheritdoc />
    public partial class StableRoleIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Roles_RoleName",
                table: "Accounts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Roles",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_RoleName",
                table: "Accounts");

            migrationBuilder.Sql("""
                ALTER TABLE "Roles" ADD COLUMN "Id" uuid NOT NULL DEFAULT gen_random_uuid();
                ALTER TABLE "Roles" ALTER COLUMN "Id" DROP DEFAULT;
                ALTER TABLE "Accounts" ADD COLUMN "RoleId" uuid;
                UPDATE "Accounts" a SET "RoleId" = r."Id" FROM "Roles" r WHERE a."RoleName" = r."Name";
                ALTER TABLE "Accounts" ALTER COLUMN "RoleId" SET NOT NULL;
                ALTER TABLE "Accounts" DROP COLUMN "RoleName";
                """);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Roles",
                table: "Roles",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Name",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_RoleId",
                table: "Accounts",
                column: "RoleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Roles_RoleId",
                table: "Accounts",
                column: "RoleId",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Roles_RoleId",
                table: "Accounts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Roles",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Roles_Name",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_RoleId",
                table: "Accounts");

            migrationBuilder.Sql("""
                ALTER TABLE "Accounts" ADD COLUMN "RoleName" character varying(50);
                UPDATE "Accounts" a SET "RoleName" = r."Name" FROM "Roles" r WHERE a."RoleId" = r."Id";
                ALTER TABLE "Accounts" ALTER COLUMN "RoleName" SET NOT NULL;
                ALTER TABLE "Accounts" DROP COLUMN "RoleId";
                ALTER TABLE "Roles" DROP COLUMN "Id";
                """);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Roles",
                table: "Roles",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_RoleName",
                table: "Accounts",
                column: "RoleName");

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Roles_RoleName",
                table: "Accounts",
                column: "RoleName",
                principalTable: "Roles",
                principalColumn: "Name",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
