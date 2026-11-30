using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261130152705_SplitAPlansChildren : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_work_items_request_id",
            schema: "flow",
            table: "work_items");

        migrationBuilder.AddColumn<List<string>>(
            name: "acceptance_criteria",
            schema: "flow",
            table: "work_items",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'::text[]");

        migrationBuilder.AddColumn<List<Guid>>(
            name: "blocked_by",
            schema: "flow",
            table: "work_items",
            type: "uuid[]",
            nullable: false,
            defaultValueSql: "'{}'::uuid[]");

        migrationBuilder.AddColumn<string>(
            name: "covers",
            schema: "flow",
            table: "work_items",
            type: "character varying(10000)",
            maxLength: 10000,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "parent_id",
            schema: "flow",
            table: "work_items",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "place_in_plan",
            schema: "flow",
            table: "work_items",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "children",
            schema: "flow",
            table: "work_item_runs",
            type: "jsonb",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_work_items_parent_id",
            schema: "flow",
            table: "work_items",
            column: "parent_id");

        migrationBuilder.CreateIndex(
            name: "ix_work_items_request_id",
            schema: "flow",
            table: "work_items",
            column: "request_id",
            unique: true,
            filter: "parent_id is null");

        migrationBuilder.AddForeignKey(
            name: "fk_work_items_work_items_parent_id",
            schema: "flow",
            table: "work_items",
            column: "parent_id",
            principalSchema: "flow",
            principalTable: "work_items",
            principalColumn: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_work_items_work_items_parent_id",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropIndex(
            name: "ix_work_items_parent_id",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropIndex(
            name: "ix_work_items_request_id",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "acceptance_criteria",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "blocked_by",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "covers",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "parent_id",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "place_in_plan",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "children",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.CreateIndex(
            name: "ix_work_items_request_id",
            schema: "flow",
            table: "work_items",
            column: "request_id",
            unique: true);
    }
}
