using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Intake.Data.Migrations;

/// <inheritdoc />
public partial class _20261205120953_KeepWhatACorrectionCorrects : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "corrects_request_id",
            schema: "intake",
            table: "requests",
            type: "uuid",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "corrects_request_id",
            schema: "intake",
            table: "requests");
    }
}
