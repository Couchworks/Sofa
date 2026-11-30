using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sofa.Flow.Data.Migrations;

/// <inheritdoc />
public partial class _20261129102934_FollowAPatternsSetOfRuns : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "run_ends_heard",
            schema: "flow",
            table: "work_items",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "step",
            schema: "flow",
            table: "work_items",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "agent_id",
            schema: "flow",
            table: "work_item_runs",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "asked_question_id",
            schema: "flow",
            table: "work_item_runs",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "gone_on_without",
            schema: "flow",
            table: "work_item_runs",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "in_step",
            schema: "flow",
            table: "work_item_runs",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "needs_a_user_because",
            schema: "flow",
            table: "work_item_runs",
            type: "character varying(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "outcome",
            schema: "flow",
            table: "work_item_runs",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "place_in_step",
            schema: "flow",
            table: "work_item_runs",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "question_answered",
            schema: "flow",
            table: "work_item_runs",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "step",
            schema: "flow",
            table: "work_item_runs",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Solo");

        migrationBuilder.AddColumn<List<Guid>>(
            name: "panel_agent_ids",
            schema: "flow",
            table: "phases",
            type: "uuid[]",
            nullable: false,
            defaultValueSql: "'{}'::uuid[]");

        migrationBuilder.Sql("""
            update flow.work_item_runs r set in_step = true
            from flow.work_items w where w.current_run_id = r.run_id;

            update flow.work_item_runs r set in_step = true, needs_a_user_because = w.waiting_because
            from flow.work_items w
            where w.state = 'AwaitsUser' and w.waiting_for = 'RunGoneWrong' and w.wait_id = r.run_id;

            update flow.work_item_runs r set in_step = true, asked_question_id = q.id, needs_a_user_because = w.waiting_because
            from flow.work_items w join flow.questions q on q.id = w.wait_id
            where w.state = 'AwaitsAnswer' and w.waiting_for = 'Question' and q.run_id = r.run_id;

            update flow.work_item_runs set outcome = substring(ended_as from 11) where ended_as like 'Finished: %';

            update flow.work_items set step = 'Solo' where phase is not null;
            """);

        migrationBuilder.DropColumn(
            name: "current_run_id",
            schema: "flow",
            table: "work_items");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "run_ends_heard",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "step",
            schema: "flow",
            table: "work_items");

        migrationBuilder.DropColumn(
            name: "agent_id",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "asked_question_id",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "gone_on_without",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "in_step",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "needs_a_user_because",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "outcome",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "place_in_step",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "question_answered",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "step",
            schema: "flow",
            table: "work_item_runs");

        migrationBuilder.DropColumn(
            name: "panel_agent_ids",
            schema: "flow",
            table: "phases");

        migrationBuilder.AddColumn<Guid>(
            name: "current_run_id",
            schema: "flow",
            table: "work_items",
            type: "uuid",
            nullable: true);
    }
}
