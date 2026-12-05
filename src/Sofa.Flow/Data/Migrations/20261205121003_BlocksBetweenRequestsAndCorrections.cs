using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261205121003_BlocksBetweenRequestsAndCorrections : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<List<Guid>>(
            name: "blocked_by_requests",
            schema: "flow",
            table: "work_items",
            type: "uuid[]",
            nullable: false,
            defaultValueSql: "'{}'::uuid[]");

        migrationBuilder.AddColumn<bool>(
            name: "blockers_moved_under",
            schema: "flow",
            table: "work_items",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<Guid>(
            name: "corrects",
            schema: "flow",
            table: "work_items",
            type: "uuid",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "blocked_by_requests",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "blockers_moved_under",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "corrects",
            schema: "flow",
            table: "work_items");
    }
}
