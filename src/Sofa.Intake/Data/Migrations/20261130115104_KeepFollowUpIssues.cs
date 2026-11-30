using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Intake.Data.Migrations;

/// <inheritdoc />
public partial class _20261130115104_KeepFollowUpIssues : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "follow_up_issues",
            schema: "intake",
            columns: table => new
            {
                work_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                finding = table.Column<int>(type: "integer", nullable: false),
                request_id = table.Column<Guid>(type: "uuid", nullable: false),
                repository = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                number = table.Column<long>(type: "bigint", nullable: false),
                url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                filed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_follow_up_issues", x => new { x.work_item_id, x.finding });
            });

        migrationBuilder.CreateIndex(
            name: "ix_follow_up_issues_request_id",
            schema: "intake",
            table: "follow_up_issues",
            column: "request_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "follow_up_issues",
            schema: "intake");
    }
}
