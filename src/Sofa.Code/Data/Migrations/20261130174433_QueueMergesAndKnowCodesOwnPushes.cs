using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Code.Data.Migrations;

/// <inheritdoc />
public partial class _20261130174433_QueueMergesAndKnowCodesOwnPushes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameTable(
            name: "undone_pushes",
            schema: "code",
            newName: "pushes_by_code",
            newSchema: "code");

        migrationBuilder.RenameColumn(
            name: "put_back_to",
            schema: "code",
            table: "pushes_by_code",
            newName: "leaves_it_at");

        migrationBuilder.RenameColumn(
            name: "undone_at",
            schema: "code",
            table: "pushes_by_code",
            newName: "made_at");

        migrationBuilder.AddColumn<string>(
            name: "why",
            schema: "code",
            table: "pushes_by_code",
            type: "character varying(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "Undoing");

        migrationBuilder.Sql("alter table code.pushes_by_code rename constraint pk_undone_pushes to pk_pushes_by_code;");

        migrationBuilder.RenameIndex(
            name: "ix_undone_pushes_ref",
            schema: "code",
            table: "pushes_by_code",
            newName: "ix_pushes_by_code_ref");

        migrationBuilder.AddColumn<string>(
            name: "head_sha",
            schema: "code",
            table: "pull_requests",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "merge_queue",
            schema: "code",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                workspace_id = table.Column<Guid>(type: "uuid", nullable: false),
                project_id = table.Column<Guid>(type: "uuid", nullable: false),
                connection_id = table.Column<Guid>(type: "uuid", nullable: false),
                repository = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                number = table.Column<long>(type: "bigint", nullable: false),
                work_item_key = table.Column<string>(type: "character varying(21)", maxLength: 21, nullable: false),
                into_branch = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                expected_head = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                queued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                merging_since = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_merge_queue", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_merge_queue_project_id_repository_number",
            schema: "code",
            table: "merge_queue",
            columns: new[] { "project_id", "repository", "number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_merge_queue_repository_into_branch",
            schema: "code",
            table: "merge_queue",
            columns: new[] { "repository", "into_branch" },
            unique: true,
            filter: "merging_since is not null");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "merge_queue",
            schema: "code");

        migrationBuilder.DropColumn(
            name: "head_sha",
            schema: "code",
            table: "pull_requests");

        migrationBuilder.Sql("delete from code.pushes_by_code where why <> 'Undoing';");

        migrationBuilder.DropColumn(
            name: "why",
            schema: "code",
            table: "pushes_by_code");

        migrationBuilder.RenameIndex(
            name: "ix_pushes_by_code_ref",
            schema: "code",
            table: "pushes_by_code",
            newName: "ix_undone_pushes_ref");

        migrationBuilder.Sql("alter table code.pushes_by_code rename constraint pk_pushes_by_code to pk_undone_pushes;");

        migrationBuilder.RenameColumn(
            name: "made_at",
            schema: "code",
            table: "pushes_by_code",
            newName: "undone_at");

        migrationBuilder.RenameColumn(
            name: "leaves_it_at",
            schema: "code",
            table: "pushes_by_code",
            newName: "put_back_to");

        migrationBuilder.RenameTable(
            name: "pushes_by_code",
            schema: "code",
            newName: "undone_pushes",
            newSchema: "code");
    }
}
