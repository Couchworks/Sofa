using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Execution.Data.Migrations;

/// <inheritdoc />
public partial class _20261206153159_KeepWhatARunProposesAndWhetherItsProjectKeepsKnowledge : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "keeps_knowledge",
            schema: "execution",
            table: "runs",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "proposals",
            schema: "execution",
            table: "runs",
            type: "jsonb",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "keeps_knowledge",
            schema: "execution",
            table: "runs");

        migrationBuilder.DropColumn(
            name: "proposals",
            schema: "execution",
            table: "runs");
    }
}
