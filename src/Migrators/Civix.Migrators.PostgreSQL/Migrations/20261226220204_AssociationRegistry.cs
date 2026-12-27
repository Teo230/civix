using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Civix.Migrators.PostgreSQL.Migrations
{
    /// <inheritdoc />
    public partial class AssociationRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Membership",
                table: "Volunteers",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "Socio");

            migrationBuilder.AddColumn<string>(
                name: "Number",
                table: "Volunteers",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProtectedDetails",
                table: "Volunteers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProtectedProposal",
                table: "Volunteers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Revision",
                table: "Volunteers",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Volunteers",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "Operativo");

            migrationBuilder.AddColumn<string>(
                name: "OrganizationDetails",
                table: "Associations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegistryConfiguration",
                table: "Associations",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Mandates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VolunteerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Start = table.Column<DateOnly>(type: "date", nullable: false),
                    End = table.Column<DateOnly>(type: "date", nullable: false),
                    ProtectedDocument = table.Column<byte[]>(type: "bytea", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mandates", x => x.Id);
                    table.CheckConstraint("valid_term", "\"Start\" <= \"End\"");
                    table.ForeignKey(
                        name: "FK_Mandates_Volunteers_VolunteerId",
                        column: x => x.VolunteerId,
                        principalTable: "Volunteers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegistryEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VolunteerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: true),
                    AtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Action = table.Column<string>(type: "text", nullable: false),
                    Membership = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistryEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegistryEvents_Volunteers_VolunteerId",
                        column: x => x.VolunteerId,
                        principalTable: "Volunteers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Kind = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Address = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    Contacts = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    Depots = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sites", x => x.Id);
                });

            // Legacy access records contain no evidence of operational status.
            migrationBuilder.Sql("""
                WITH numbered AS (
                    SELECT "Id", row_number() OVER (ORDER BY "Id")::text AS n FROM "Volunteers"
                )
                UPDATE "Volunteers" v
                SET "Number" = 'V-' || lpad(n, greatest(5, length(n)), '0'),
                    "Membership" = 'Da verificare', "Status" = 'Da verificare'
                FROM numbered WHERE v."Id" = numbered."Id";

                INSERT INTO "RegistryEvents" ("Id", "VolunteerId", "AtUtc", "Action", "Membership", "Status")
                SELECT gen_random_uuid(), "Id", now(), 'Migrazione 0.3.0', "Membership", "Status"
                FROM "Volunteers";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Volunteers_Number",
                table: "Volunteers",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mandates_VolunteerId",
                table: "Mandates",
                column: "VolunteerId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistryEvents_VolunteerId",
                table: "RegistryEvents",
                column: "VolunteerId");

            migrationBuilder.CreateIndex(
                name: "IX_Sites_Name",
                table: "Sites",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Mandates");

            migrationBuilder.DropTable(
                name: "RegistryEvents");

            migrationBuilder.DropTable(
                name: "Sites");

            migrationBuilder.DropIndex(
                name: "IX_Volunteers_Number",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "Membership",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "Number",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "ProtectedDetails",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "ProtectedProposal",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "OrganizationDetails",
                table: "Associations");

            migrationBuilder.DropColumn(
                name: "RegistryConfiguration",
                table: "Associations");
        }
    }
}
