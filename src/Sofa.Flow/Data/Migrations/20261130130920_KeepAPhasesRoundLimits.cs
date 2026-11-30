using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261130130920_KeepAPhasesRoundLimits : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "discussion_rounds",
            schema: "flow",
            table: "phases",
            type: "integer",
            nullable: false,
            defaultValue: 2);

        migrationBuilder.AddColumn<int>(
            name: "fix_rounds",
            schema: "flow",
            table: "phases",
            type: "integer",
            nullable: false,
            defaultValue: 2);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "discussion_rounds",
            schema: "flow",
            table: "phases");

        migrationBuilder.DropColumn(
            name: "fix_rounds",
            schema: "flow",
            table: "phases");
    }
}
