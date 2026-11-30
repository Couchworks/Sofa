using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261130101758_FollowADiscussionsRounds : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "round",
            schema: "flow",
            table: "work_item_runs",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "ran_out_of_rounds",
            schema: "flow",
            table: "phase_ends",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "round",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "ran_out_of_rounds",
            schema: "flow",
            table: "phase_ends");
    }
}
