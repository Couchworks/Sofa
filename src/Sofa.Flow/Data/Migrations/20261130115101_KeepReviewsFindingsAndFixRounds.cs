using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261130115101_KeepReviewsFindingsAndFixRounds : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "fix_rounds",
            schema: "flow",
            table: "work_items",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "fix_rounds_granted",
            schema: "flow",
            table: "work_items",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "findings",
            schema: "flow",
            columns: table => new
            {
                work_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                number = table.Column<int>(type: "integer", nullable: false),
                round = table.Column<int>(type: "integer", nullable: false),
                raised_by_run_id = table.Column<Guid>(type: "uuid", nullable: false),
                reviewer_id = table.Column<Guid>(type: "uuid", nullable: true),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                detail = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: false),
                blocking = table.Column<bool>(type: "boolean", nullable: false),
                file = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                from_line = table.Column<int>(type: "integer", nullable: true),
                to_line = table.Column<int>(type: "integer", nullable: true),
                raised_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                settled_as = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                reason = table.Column<string>(type: "character varying(2200)", maxLength: 2200, nullable: true),
                settled_by_run_id = table.Column<Guid>(type: "uuid", nullable: true),
                settled_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                settled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                fix_round = table.Column<int>(type: "integer", nullable: true),
                follow_up_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_findings", x => new { x.work_item_id, x.number });
                table.ForeignKey(
                    name: "fk_findings_work_items_work_item_id",
                    column: x => x.work_item_id,
                    principalSchema: "flow",
                    principalTable: "work_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "findings",
            schema: "flow");

        migrationBuilder.DropColumn(
            name: "fix_rounds",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "fix_rounds_granted",
            schema: "flow",
            table: "work_items");
    }
}
