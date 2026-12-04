using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Execution.Data.Migrations;

/// <inheritdoc />
public partial class _20261204133548_KeepAShowcasesPreviewAndChecks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "checks",
            schema: "execution",
            table: "runs",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "preview_address",
            schema: "execution",
            table: "runs",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "checks",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "preview_address",
            schema: "execution",
            table: "runs");
    }
}
