using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261205173159_FollowUpsAsWorkItems : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_work_items_request_id",
            schema: "flow",
            table: "work_items");

        migrationBuilder.AddColumn<bool>(
            name: "followed_up_merged",
            schema: "flow",
            table: "work_items",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<Guid>(
            name: "follows_up",
            schema: "flow",
            table: "work_items",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "follows_up_finding",
            schema: "flow",
            table: "work_items",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "follow_up_key",
            schema: "flow",
            table: "findings",
            type: "character varying(21)",
            maxLength: 21,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_work_items_follows_up",
            schema: "flow",
            table: "work_items",
            column: "follows_up");

        migrationBuilder.CreateIndex(
            name: "ix_work_items_request_id",
            schema: "flow",
            table: "work_items",
            column: "request_id",
            unique: true,
            filter: "parent_id is null and follows_up is null");

        migrationBuilder.AddForeignKey(
            name: "fk_work_items_work_items_follows_up",
            schema: "flow",
            table: "work_items",
            column: "follows_up",
            principalSchema: "flow",
            principalTable: "work_items",
            principalColumn: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_work_items_work_items_follows_up",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropIndex(
            name: "ix_work_items_follows_up",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropIndex(
            name: "ix_work_items_request_id",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "followed_up_merged",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "follows_up",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "follows_up_finding",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "follow_up_key",
            schema: "flow",
            table: "findings");

        migrationBuilder.CreateIndex(
            name: "ix_work_items_request_id",
            schema: "flow",
            table: "work_items",
            column: "request_id",
            unique: true,
            filter: "parent_id is null");
    }
}
