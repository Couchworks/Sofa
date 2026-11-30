using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Intake.Data.Migrations;

/// <inheritdoc />
public partial class _20261130152832_KeepChildrensReportsAndTheSplitReport : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_report_comments",
            schema: "intake",
            table: "report_comments");

        migrationBuilder.AddColumn<long>(
            name: "split_report_comment_id",
            schema: "intake",
            table: "requests",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "child_key",
            schema: "intake",
            table: "report_comments",
            type: "character varying(40)",
            maxLength: 40,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddPrimaryKey(
            name: "pk_report_comments",
            schema: "intake",
            table: "report_comments",
            columns: new[] { "request_id", "phase", "child_key" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_report_comments",
            schema: "intake",
            table: "report_comments");

        migrationBuilder.DropColumn(
            name: "split_report_comment_id",
            schema: "intake",
            table: "requests");

        migrationBuilder.DropColumn(
            name: "child_key",
            schema: "intake",
            table: "report_comments");

        migrationBuilder.AddPrimaryKey(
            name: "pk_report_comments",
            schema: "intake",
            table: "report_comments",
            columns: new[] { "request_id", "phase" });
    }
}
