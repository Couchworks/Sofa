using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Execution.Data.Migrations;

/// <inheritdoc />
public partial class _20261207115958_KeepARunsFiguresAndWhenItsOutputEnded : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "ended_by_its_agent",
            schema: "execution",
            table: "runs",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "figures",
            schema: "execution",
            table: "runs",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "output_ended",
            schema: "execution",
            table: "runs",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ended_by_its_agent",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "figures",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "output_ended",
            schema: "execution",
            table: "runs");
    }
}
