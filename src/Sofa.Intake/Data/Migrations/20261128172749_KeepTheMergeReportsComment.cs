using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Intake.Data.Migrations;

/// <inheritdoc />
public partial class _20261128172749_KeepTheMergeReportsComment : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "merge_report_comment_id",
            schema: "intake",
            table: "requests",
            type: "bigint",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "merge_report_comment_id",
            schema: "intake",
            table: "requests");
    }
}
