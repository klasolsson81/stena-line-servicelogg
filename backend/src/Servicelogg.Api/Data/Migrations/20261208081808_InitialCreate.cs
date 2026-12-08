using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Servicelogg.Api.Data.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AspNetRoles",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Routes",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Routes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Ships",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Ships", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Terminals",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Terminals", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetRoleClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                RoleId = table.Column<string>(type: "text", nullable: false),
                ClaimType = table.Column<string>(type: "text", nullable: true),
                ClaimValue = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUsers",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                DisplayName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ShipId = table.Column<int>(type: "integer", nullable: true),
                TerminalId = table.Column<int>(type: "integer", nullable: true),
                UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                PasswordHash = table.Column<string>(type: "text", nullable: true),
                SecurityStamp = table.Column<string>(type: "text", nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                PhoneNumber = table.Column<string>(type: "text", nullable: true),
                PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                table.CheckConstraint("CK_AspNetUsers_AtMostOneUnit", "(\"ShipId\" IS NULL OR \"TerminalId\" IS NULL)");
                table.ForeignKey(
                    name: "FK_AspNetUsers_Ships_ShipId",
                    column: x => x.ShipId,
                    principalTable: "Ships",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AspNetUsers_Terminals_TerminalId",
                    column: x => x.TerminalId,
                    principalTable: "Terminals",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Departures",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                RouteId = table.Column<int>(type: "integer", nullable: false),
                ShipId = table.Column<int>(type: "integer", nullable: false),
                FromTerminalId = table.Column<int>(type: "integer", nullable: false),
                ToTerminalId = table.Column<int>(type: "integer", nullable: false),
                DepartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ArrivesAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Departures", x => x.Id);
                table.ForeignKey(
                    name: "FK_Departures_Routes_RouteId",
                    column: x => x.RouteId,
                    principalTable: "Routes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Departures_Ships_ShipId",
                    column: x => x.ShipId,
                    principalTable: "Ships",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Departures_Terminals_FromTerminalId",
                    column: x => x.FromTerminalId,
                    principalTable: "Terminals",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Departures_Terminals_ToTerminalId",
                    column: x => x.ToTerminalId,
                    principalTable: "Terminals",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                UserId = table.Column<string>(type: "text", nullable: false),
                ClaimType = table.Column<string>(type: "text", nullable: true),
                ClaimValue = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserLogins",
            columns: table => new
            {
                LoginProvider = table.Column<string>(type: "text", nullable: false),
                ProviderKey = table.Column<string>(type: "text", nullable: false),
                ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                UserId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                table.ForeignKey(
                    name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserRoles",
            columns: table => new
            {
                UserId = table.Column<string>(type: "text", nullable: false),
                RoleId = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserTokens",
            columns: table => new
            {
                UserId = table.Column<string>(type: "text", nullable: false),
                LoginProvider = table.Column<string>(type: "text", nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                Value = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                table.ForeignKey(
                    name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "HandoverNotes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ShipId = table.Column<int>(type: "integer", nullable: true),
                TerminalId = table.Column<int>(type: "integer", nullable: true),
                Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                CreatedById = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HandoverNotes", x => x.Id);
                table.CheckConstraint("CK_HandoverNotes_OneUnit", "(\"ShipId\" IS NULL) <> (\"TerminalId\" IS NULL)");
                table.ForeignKey(
                    name: "FK_HandoverNotes_AspNetUsers_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_HandoverNotes_Ships_ShipId",
                    column: x => x.ShipId,
                    principalTable: "Ships",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_HandoverNotes_Terminals_TerminalId",
                    column: x => x.TerminalId,
                    principalTable: "Terminals",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<string>(type: "text", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UsedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_RefreshTokens_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PassengerMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                DepartureId = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                IsHidden = table.Column<bool>(type: "boolean", nullable: false),
                CreatedById = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ChangedById = table.Column<string>(type: "text", nullable: true),
                ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PassengerMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_PassengerMessages_AspNetUsers_ChangedById",
                    column: x => x.ChangedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PassengerMessages_AspNetUsers_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PassengerMessages_Departures_DepartureId",
                    column: x => x.DepartureId,
                    principalTable: "Departures",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Problems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ShipId = table.Column<int>(type: "integer", nullable: true),
                TerminalId = table.Column<int>(type: "integer", nullable: true),
                ReportedDepartureId = table.Column<int>(type: "integer", nullable: true),
                ResolvedDepartureId = table.Column<int>(type: "integer", nullable: true),
                Category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Location = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Severity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                ClosingNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                AssigneeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                CreatedById = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ClosedById = table.Column<string>(type: "text", nullable: true),
                ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Problems", x => x.Id);
                table.CheckConstraint("CK_Problems_OneOwner", "(\"ShipId\" IS NULL) <> (\"TerminalId\" IS NULL)");
                table.CheckConstraint("CK_Problems_ReportedDepartureOnlyOnboard", "(\"ShipId\" IS NULL) = (\"ReportedDepartureId\" IS NULL)");
                table.ForeignKey(
                    name: "FK_Problems_AspNetUsers_ClosedById",
                    column: x => x.ClosedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Problems_AspNetUsers_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Problems_Departures_ReportedDepartureId",
                    column: x => x.ReportedDepartureId,
                    principalTable: "Departures",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Problems_Departures_ResolvedDepartureId",
                    column: x => x.ResolvedDepartureId,
                    principalTable: "Departures",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Problems_Ships_ShipId",
                    column: x => x.ShipId,
                    principalTable: "Ships",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Problems_Terminals_TerminalId",
                    column: x => x.TerminalId,
                    principalTable: "Terminals",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AspNetRoleClaims_RoleId",
            table: "AspNetRoleClaims",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "RoleNameIndex",
            table: "AspNetRoles",
            column: "NormalizedName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserClaims_UserId",
            table: "AspNetUserClaims",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserLogins_UserId",
            table: "AspNetUserLogins",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserRoles_RoleId",
            table: "AspNetUserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "EmailIndex",
            table: "AspNetUsers",
            column: "NormalizedEmail");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUsers_ShipId",
            table: "AspNetUsers",
            column: "ShipId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUsers_TerminalId",
            table: "AspNetUsers",
            column: "TerminalId");

        migrationBuilder.CreateIndex(
            name: "UserNameIndex",
            table: "AspNetUsers",
            column: "NormalizedUserName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Departures_Code",
            table: "Departures",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Departures_FromTerminalId",
            table: "Departures",
            column: "FromTerminalId");

        migrationBuilder.CreateIndex(
            name: "IX_Departures_RouteId",
            table: "Departures",
            column: "RouteId");

        migrationBuilder.CreateIndex(
            name: "IX_Departures_ShipId_ArrivesAt",
            table: "Departures",
            columns: new[] { "ShipId", "ArrivesAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Departures_ToTerminalId",
            table: "Departures",
            column: "ToTerminalId");

        migrationBuilder.CreateIndex(
            name: "IX_HandoverNotes_CreatedById",
            table: "HandoverNotes",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_HandoverNotes_ShipId",
            table: "HandoverNotes",
            column: "ShipId");

        migrationBuilder.CreateIndex(
            name: "IX_HandoverNotes_TerminalId",
            table: "HandoverNotes",
            column: "TerminalId");

        migrationBuilder.CreateIndex(
            name: "IX_PassengerMessages_ChangedById",
            table: "PassengerMessages",
            column: "ChangedById");

        migrationBuilder.CreateIndex(
            name: "IX_PassengerMessages_CreatedById",
            table: "PassengerMessages",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_PassengerMessages_DepartureId",
            table: "PassengerMessages",
            column: "DepartureId");

        migrationBuilder.CreateIndex(
            name: "IX_Problems_ClosedById",
            table: "Problems",
            column: "ClosedById");

        migrationBuilder.CreateIndex(
            name: "IX_Problems_CreatedById",
            table: "Problems",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Problems_ReportedDepartureId",
            table: "Problems",
            column: "ReportedDepartureId");

        migrationBuilder.CreateIndex(
            name: "IX_Problems_ResolvedDepartureId",
            table: "Problems",
            column: "ResolvedDepartureId");

        migrationBuilder.CreateIndex(
            name: "IX_Problems_ShipId",
            table: "Problems",
            column: "ShipId");

        migrationBuilder.CreateIndex(
            name: "IX_Problems_TerminalId",
            table: "Problems",
            column: "TerminalId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_FamilyId",
            table: "RefreshTokens",
            column: "FamilyId");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            table: "RefreshTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            table: "RefreshTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Routes_Name",
            table: "Routes",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Ships_Name",
            table: "Ships",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Terminals_Name",
            table: "Terminals",
            column: "Name",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AspNetRoleClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserLogins");

        migrationBuilder.DropTable(
            name: "AspNetUserRoles");

        migrationBuilder.DropTable(
            name: "AspNetUserTokens");

        migrationBuilder.DropTable(
            name: "HandoverNotes");

        migrationBuilder.DropTable(
            name: "PassengerMessages");

        migrationBuilder.DropTable(
            name: "Problems");

        migrationBuilder.DropTable(
            name: "RefreshTokens");

        migrationBuilder.DropTable(
            name: "AspNetRoles");

        migrationBuilder.DropTable(
            name: "Departures");

        migrationBuilder.DropTable(
            name: "AspNetUsers");

        migrationBuilder.DropTable(
            name: "Routes");

        migrationBuilder.DropTable(
            name: "Ships");

        migrationBuilder.DropTable(
            name: "Terminals");
    }
}
