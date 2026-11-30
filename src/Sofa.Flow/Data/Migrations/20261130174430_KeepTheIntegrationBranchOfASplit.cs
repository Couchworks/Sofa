using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261130174430_KeepTheIntegrationBranchOfASplit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "integration_branch",
            schema: "flow",
            table: "work_items",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "pull_request_base_branch",
            schema: "flow",
            table: "work_items",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "integration_branch",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "pull_request_base_branch",
            schema: "flow",
            table: "work_items");
    }
}
