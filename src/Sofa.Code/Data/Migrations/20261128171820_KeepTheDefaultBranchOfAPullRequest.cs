using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Code.Data.Migrations;

/// <inheritdoc />
public partial class _20261128171820_KeepTheDefaultBranchOfAPullRequest : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "default_branch",
            schema: "code",
            table: "pull_requests",
            type: "character varying(255)",
            maxLength: 255,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "default_branch",
            schema: "code",
            table: "pull_requests");
    }
}
