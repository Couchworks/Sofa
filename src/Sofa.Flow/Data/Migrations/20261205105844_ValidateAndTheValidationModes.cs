using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261205105844_ValidateAndTheValidationModes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "accepted_at",
            schema: "flow",
            table: "work_items",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "accepted_by_git_hub_login",
            schema: "flow",
            table: "work_items",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "accepted_by_user_id",
            schema: "flow",
            table: "work_items",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "accepted_head",
            schema: "flow",
            table: "work_items",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "merge_started_at",
            schema: "flow",
            table: "work_items",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "validating_head",
            schema: "flow",
            table: "work_items",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "validation",
            schema: "flow",
            table: "work_items",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "validation_mode_chosen",
            schema: "flow",
            table: "work_items",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "validation_mode",
            schema: "flow",
            table: "projects",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Gated");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "accepted_at",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "accepted_by_git_hub_login",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "accepted_by_user_id",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "accepted_head",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "merge_started_at",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "validating_head",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "validation",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "validation_mode_chosen",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "validation_mode",
            schema: "flow",
            table: "projects");
    }
}
