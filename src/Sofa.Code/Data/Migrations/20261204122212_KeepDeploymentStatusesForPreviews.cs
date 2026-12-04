using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Code.Data.Migrations;

/// <inheritdoc />
public partial class _20261204122212_KeepDeploymentStatusesForPreviews : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "deployments_read_of_commit",
            schema: "code",
            table: "pull_requests",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "preview_environment",
            schema: "code",
            table: "bindings",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "preview_statuses",
            schema: "code",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                repository = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                environment = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                commit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                status_id = table.Column<long>(type: "bigint", nullable: false),
                state = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                address = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                log_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_preview_statuses", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_preview_statuses_repository_environment_commit",
            schema: "code",
            table: "preview_statuses",
            columns: new[] { "repository", "environment", "commit" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "preview_statuses",
            schema: "code");

        migrationBuilder.DropColumn(
            name: "deployments_read_of_commit",
            schema: "code",
            table: "pull_requests");

        migrationBuilder.DropColumn(
            name: "preview_environment",
            schema: "code",
            table: "bindings");
    }
}
