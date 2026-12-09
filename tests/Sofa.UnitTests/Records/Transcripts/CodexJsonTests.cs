using Sofa.Contracts.Records;
using Sofa.Records.Transcripts;

namespace Sofa.UnitTests.Records.Transcripts;

public class CodexJsonTests
{
    [Fact]
    public void The_start_says_the_model_Execution_started_it_on_and_the_tools_its_Sandbox_allows()
    {
        var converted = CodexJson.Convert("""{"type":"thread.started","thread_id":"01a25b5d-e840-7472-86ec-2c623890ae53"}""",
            ["mcp__sofa__read_work_item", "mcp__sofa__finish"], "gpt-6.1-terra");

        var start = Assert.Single(converted.Entries);
        Assert.Equal(TranscriptRole.System, start.Role);
        Assert.Equal("Codex started on gpt-6.1-terra. Tools allowed: mcp__sofa__read_work_item, mcp__sofa__finish.", start.Text);
    }

    [Fact]
    public void An_agent_message_becomes_the_assistants_text_and_reasoning_is_left_out()
    {
        var said = CodexJson.Convert("""{"type":"item.completed","item":{"id":"item_1","type":"agent_message","text":"Let me read it."}}""");
        var reasoned = CodexJson.Convert("""{"type":"item.completed","item":{"id":"item_0","type":"reasoning","text":"Thinking about it."}}""");

        Assert.Equal((TranscriptRole.Assistant, "Let me read it."), (Assert.Single(said.Entries).Role, said.Entries[0].Text));
        Assert.Empty(reasoned.Entries);
    }

    [Fact]
    public void An_MCP_tool_call_becomes_the_call_and_its_result_named_as_Claude_Code_names_it_once_it_completes()
    {
        var started = CodexJson.Convert(
            """{"type":"item.started","item":{"id":"item_2","type":"mcp_tool_call","server":"sofa","tool":"read_work_item","arguments":{},"result":null,"error":null,"status":"in_progress"}}""");
        var completed = CodexJson.Convert(
            """{"type":"item.completed","item":{"id":"item_2","type":"mcp_tool_call","server":"sofa","tool":"read_work_item","arguments":{"part":2},"result":{"content":[{"type":"text","text":"# The Work Item\nDo it."}],"structured_content":null},"error":null,"status":"completed"}}""");

        Assert.Empty(started.Entries);
        var call = Assert.Single(completed.Entries);
        Assert.Equal((TranscriptRole.Assistant, "item_2", "mcp__sofa__read_work_item", """{"part":2}""", "# The Work Item\nDo it."),
            (call.Role, call.ToolUseId, call.ToolName, call.ToolInput!.ToJsonString(), call.ToolResult));
    }

    [Fact]
    public void A_failed_MCP_tool_call_keeps_its_error_as_the_result()
    {
        var converted = CodexJson.Convert(
            """{"type":"item.completed","item":{"id":"item_5","type":"mcp_tool_call","server":"sofa","tool":"finish","arguments":{"outcome":"done"},"result":null,"error":{"message":"The Run wasn't finished: no such outcome."},"status":"failed"}}""");

        Assert.Equal("The Run wasn't finished: no such outcome.", Assert.Single(converted.Entries).ToolResult);
    }

    [Fact]
    public void A_command_becomes_a_Shell_call_with_its_output_and_any_exit_code_but_success()
    {
        var passed = CodexJson.Convert(
            """{"type":"item.completed","item":{"id":"item_3","type":"command_execution","command":"/bin/sh -lc 'git log -1'","aggregated_output":"commit abc\n","exit_code":0,"status":"completed"}}""");
        var failed = CodexJson.Convert(
            """{"type":"item.completed","item":{"id":"item_4","type":"command_execution","command":"/bin/sh -lc 'touch README.md'","aggregated_output":"touch: cannot touch 'README.md': Permission denied\n","exit_code":1,"status":"failed"}}""");

        var call = Assert.Single(passed.Entries);
        Assert.Equal(("Shell", "/bin/sh -lc 'git log -1'", "commit abc\n"),
            (call.ToolName, call.ToolInput!["command"]!.GetValue<string>(), call.ToolResult));
        Assert.Equal("touch: cannot touch 'README.md': Permission denied\n(exit code 1)", Assert.Single(failed.Entries).ToolResult);
    }

    [Fact]
    public void A_file_change_becomes_a_FileChange_call_listing_each_path_and_what_happened_to_it()
    {
        var converted = CodexJson.Convert(
            """{"type":"item.completed","item":{"id":"item_3","type":"file_change","changes":[{"path":"/work/demo/b.txt","kind":"add"},{"path":"/work/demo/a.txt","kind":"update"}],"status":"completed"}}""");

        var call = Assert.Single(converted.Entries);
        Assert.Equal(("FileChange", """{"changes":[{"path":"/work/demo/b.txt","kind":"add"},{"path":"/work/demo/a.txt","kind":"update"}]}""", "add /work/demo/b.txt\nupdate /work/demo/a.txt"),
            (call.ToolName, call.ToolInput!.ToJsonString(), call.ToolResult));
    }

    [Fact]
    public void An_item_of_another_kind_is_kept_as_a_call_named_by_its_kind()
    {
        var converted = CodexJson.Convert(
            """{"type":"item.completed","item":{"id":"item_7","type":"web_search","query":"sofa factory","status":"completed"}}""");

        var call = Assert.Single(converted.Entries);
        Assert.Equal(("web_search", """{"query":"sofa factory"}"""), (call.ToolName, call.ToolInput!.ToJsonString()));
    }

    [Fact]
    public void The_turn_ending_says_how_it_ended_and_its_failure_or_an_error_says_why()
    {
        var completed = CodexJson.Convert(
            """{"type":"turn.completed","usage":{"input_tokens":400,"cached_input_tokens":160,"cache_write_input_tokens":0,"output_tokens":80,"reasoning_output_tokens":20}}""");
        var failed = CodexJson.Convert("""{"type":"turn.failed","error":{"message":"stream disconnected"}}""");
        var error = CodexJson.Convert("""{"type":"error","message":"Reconnecting... 1/5"}""");

        Assert.Equal("Ended: completed.", Assert.Single(completed.Entries).Text);
        Assert.Equal("Ended: failed. stream disconnected", Assert.Single(failed.Entries).Text);
        Assert.Equal((TranscriptRole.System, "error: Reconnecting... 1/5"), (Assert.Single(error.Entries).Role, error.Entries[0].Text));
    }

    [Theory]
    [InlineData("""{"type":"turn.started"}""")]
    [InlineData("""{"type":"item.updated","item":{"id":"item_9","type":"todo_list","items":[]}}""")]
    [InlineData("")]
    public void What_says_nothing_new_becomes_no_entry(string line)
    {
        Assert.Empty(CodexJson.Convert(line).Entries);
    }

    [Fact]
    public void A_line_that_isnt_JSON_is_kept_as_a_system_entry()
    {
        Assert.Equal("Reading additional input from stdin...", Assert.Single(CodexJson.Convert("Reading additional input from stdin...").Entries).Text);
    }
}
