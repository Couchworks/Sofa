using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Code.Data.Migrations;

/// <inheritdoc />
public partial class _20261205115011_MakeABlockedRequestsIntegrationBranch : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "integration_branches_under_merge",
            schema: "code",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                repository = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                branch = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                since = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_integration_branches_under_merge", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_integration_branches_under_merge_repository",
            schema: "code",
            table: "integration_branches_under_merge",
            column: "repository");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "integration_branches_under_merge",
            schema: "code");
    }
}
