using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Execution.Data.Migrations;

/// <inheritdoc />
public partial class _20261130101801_KeepTheRunsStepOfItsPattern : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "step",
            schema: "execution",
            table: "runs",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Solo");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "step",
            schema: "execution",
            table: "runs");
    }
}
