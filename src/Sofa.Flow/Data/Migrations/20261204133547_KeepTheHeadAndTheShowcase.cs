using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261204133547_KeepTheHeadAndTheShowcase : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "awaiting_preview_since",
            schema: "flow",
            table: "work_items",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "head",
            schema: "flow",
            table: "work_items",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "showcasing_address",
            schema: "flow",
            table: "work_items",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "showcasing_commit",
            schema: "flow",
            table: "work_items",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "checks",
            schema: "flow",
            table: "work_item_runs",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "showcased_address",
            schema: "flow",
            table: "work_item_runs",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "showcased_commit",
            schema: "flow",
            table: "work_item_runs",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "awaiting_preview_since",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "head",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "showcasing_address",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "showcasing_commit",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "checks",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "showcased_address",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "showcased_commit",
            schema: "flow",
            table: "work_item_runs");
    }
}
