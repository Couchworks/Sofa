using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261204122333_KeepPreviewsAndAProjectsPreviewEnvironment : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "preview_address",
            schema: "flow",
            table: "work_items",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "preview_commit",
            schema: "flow",
            table: "work_items",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "preview_description",
            schema: "flow",
            table: "work_items",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "preview_log_url",
            schema: "flow",
            table: "work_items",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "preview_state",
            schema: "flow",
            table: "work_items",
            type: "character varying(10)",
            maxLength: 10,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "preview_environment",
            schema: "flow",
            table: "projects",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "preview_address",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "preview_commit",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "preview_description",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "preview_log_url",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "preview_state",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "preview_environment",
            schema: "flow",
            table: "projects");
    }
}
