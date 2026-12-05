using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Code.Data.Migrations;

/// <inheritdoc />
public partial class _20261205110015_KeepWhoMergedAPullRequest : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "merged_by_account_id",
            schema: "code",
            table: "pull_requests",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "merged_by_login",
            schema: "code",
            table: "pull_requests",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "merged_by_account_id",
            schema: "code",
            table: "pull_requests");

        migrationBuilder.DropColumn(
            name: "merged_by_login",
            schema: "code",
            table: "pull_requests");
    }
}
