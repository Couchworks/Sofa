using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Execution.Data.Migrations;

/// <inheritdoc />
public partial class _20261130115102_KeepARunsFindingsAndSettlements : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "findings",
            schema: "execution",
            table: "runs",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<List<int>>(
            name: "findings_to_settle",
            schema: "execution",
            table: "runs",
            type: "integer[]",
            nullable: false,
            defaultValueSql: "'{}'::integer[]");

        migrationBuilder.AddColumn<string>(
            name: "settlements",
            schema: "execution",
            table: "runs",
            type: "jsonb",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "findings",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "findings_to_settle",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "settlements",
            schema: "execution",
            table: "runs");
    }
}
