using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sofa.Contracts;

namespace Sofa.IntegrationTests;

public class ProjectTests(SofaApp sofa)
{

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_Admin_creates_Project_DEMO_bound_to_a_Repository_and_it_shows_its_Flow_with_Plans_Panel_Reviews_Reviewers_the_Integrator_the_Showcaser_Validate_Gated_and_its_Agents()
    {
        var demo = await TheDemoProjectAsync();

        Assert.Equal("DEMO", demo.Key);
        Assert.Equal(new Binding(await ConnectionAsync(), "acme/demo", "sofa"), demo.Requests);
        Assert.Equal(["acme/demo"], demo.Code.Repositories);
        Assert.Equal(["Triage", "Spec", "Plan", "Implement", "Review", "Integrate", "Showcase", "Validate"], demo.Phases.Select(p => p.Name));
        Assert.Equal(["Solo", "Solo", "Panel", "Solo", "ReviewAndTriage", "Solo", "Solo", "Solo"], demo.Phases.Select(p => p.Pattern));
        Assert.Equal("Gated", demo.ValidationMode);
        Assert.Equal(["Triager", "Lead", "Builder", "Planner", "Planner", "Planner", "Reviewer", "Reviewer", "Reviewer", "Integrator",
                "Showcaser"],
            demo.Agents.Select(a => a.Role));
        Assert.Equal(("Showcase", "Auto", demo.Agents.Single(a => a.Role == "Showcaser").Id),
            (demo.Phases.Single(p => p.Name == "Showcase").Sandbox, demo.Phases.Single(p => p.Name == "Showcase").Gate,
                demo.Phases.Single(p => p.Name == "Showcase").CastAgentId));
        Assert.Equal(("IntegrationBranch", "Auto", demo.Agents.Single(a => a.Role == "Integrator").Id),
            (demo.Phases.Single(p => p.Name == "Integrate").Sandbox, demo.Phases.Single(p => p.Name == "Integrate").Gate,
                demo.Phases.Single(p => p.Name == "Integrate").CastAgentId));
        Assert.Equal(["Correctness Reviewer", "Standards Reviewer"],
            demo.Phases.Single(p => p.Name == "Review").Panel.Select(id => demo.Agents.Single(a => a.Id == id).Name));
        Assert.Equal(("ReadOnlyOnItsBranch", "Auto"), (demo.Phases.Single(p => p.Name == "Review").Sandbox, demo.Phases.Single(p => p.Name == "Review").Gate));
        Assert.Equal(["Simplest Planner", "Robust Planner", "Experience Planner"],
            demo.Phases.Single(p => p.Name == "Plan").Panel.Select(id => demo.Agents.Single(a => a.Id == id).Name));
        Assert.Equal("Approve", demo.Phases.Single(p => p.Name == "Spec").Gate);
        Assert.Equal("OwnBranch", demo.Phases.Single(p => p.Name == "Implement").Sandbox);
        Assert.Equal(demo.Agents.Single(a => a.Role == "Lead").Id, demo.Phases.Single(p => p.Name == "Plan").CastAgentId);
    }

    [Fact]
    public async Task Every_User_of_the_Workspace_sees_its_Projects()
    {
        await TheDemoProjectAsync();
        using var bea = await sofa.BeaSignedInAsync(Cancellation);

        using var response = await bea.GetWithTokenAsync($"{await WorkspaceApiAsync()}/projects", Cancellation);
        var projects = await response.Content.ReadFromJsonAsync<List<ProjectSummary>>(Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(projects!, project => project.Key == "DEMO" && project.RequestRepository == "acme/demo");
    }

    [Fact]
    public async Task A_key_already_taken_in_the_Workspace_is_refused()
    {
        await TheDemoProjectAsync();
        using var ada = await sofa.AdaSignedInAsync(Cancellation);

        using var response = await ada.PostAsJsonAsync($"{await WorkspaceApiAsync()}/projects",
            await NewProjectAsync(" demo ", "Another demo"), Cancellation);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("already has a Project DEMO", await ProblemOf(response));
    }

    [Fact]
    public async Task A_new_Projects_Agents_name_a_Level_and_no_vendor_and_its_vendor_order_is_Anthropic_then_OpenAI()
    {
        var project = await CreateAsync("LEVELS");

        Assert.Equal(("Easy", "Hard"),
            (project.Agents.Single(a => a.Role == "Triager").Level, project.Agents.Single(a => a.Role == "Lead").Level));
        Assert.All(project.Agents, agent => Assert.Null(agent.PinnedVendor));
        Assert.Equal(["Anthropic", "OpenAI"], project.VendorOrder);
    }

    [Fact]
    public async Task A_User_with_Write_changes_the_Leads_Level_and_pins_it_to_a_vendor_and_it_sticks()
    {
        var project = await CreateAsync("PINS");
        var lead = project.Agents.Single(a => a.Role == "Lead");
        using var bea = await sofa.BeaSignedInAsync(Cancellation);

        using var changed = await bea.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/PINS/agents/{lead.Id}",
            new { role = "Lead", instructions = lead.Instructions, level = "Medium", pinnedVendor = "OpenAI" }, Cancellation);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        var readAgain = await ProjectAsync(ada, "PINS");

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal(("Medium", "OpenAI"), (readAgain.Agents.Single(a => a.Id == lead.Id).Level, readAgain.Agents.Single(a => a.Id == lead.Id).PinnedVendor));
        Assert.Equal(("Hard", null), (readAgain.Agents.Single(a => a.Role == "Builder").Level, readAgain.Agents.Single(a => a.Role == "Builder").PinnedVendor));
    }

    [Fact]
    public async Task An_Admin_puts_OpenAI_first_in_a_Projects_vendor_order_and_an_order_naming_a_vendor_twice_is_refused()
    {
        await CreateAsync("ORDER");
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var bea = await sofa.BeaSignedInAsync(Cancellation);

        using var byBea = await bea.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/ORDER/vendor-order",
            new { order = new[] { "OpenAI" } }, Cancellation);
        using var twice = await ada.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/ORDER/vendor-order",
            new { order = new[] { "OpenAI", "OpenAI" } }, Cancellation);
        using var reordered = await ada.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/ORDER/vendor-order",
            new { order = new[] { "OpenAI" } }, Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, byBea.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, twice.StatusCode);
        Assert.Equal(HttpStatusCode.OK, reordered.StatusCode);
        Assert.Equal(["OpenAI", "Anthropic"], (await ProjectAsync(ada, "ORDER")).VendorOrder);
    }

    [Fact]
    public async Task A_User_with_Write_changes_a_Phases_cast_Gate_and_Sandbox()
    {
        var project = await CreateAsync("CAST");
        var builder = project.Agents.Single(a => a.Role == "Builder");
        using var bea = await sofa.BeaSignedInAsync(Cancellation);

        using var changed = await bea.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/CAST/phases/Plan",
            new { castAgentId = builder.Id, gate = "ReviewAfterwards", sandbox = "OwnBranch" }, Cancellation);
        var plan = (await changed.Content.ReadFromJsonAsync<Project>(Cancellation))!.Phases.Single(p => p.Name == "Plan");

        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        Assert.Equal((builder.Id, "ReviewAfterwards", "OwnBranch"), (plan.CastAgentId, plan.Gate, plan.Sandbox));
    }

    [Fact]
    public async Task A_User_lowers_Plans_Panel_to_two_Planners_and_its_Discussion_to_no_rounds_and_adds_the_security_Reviewer_with_three_fix_rounds()
    {
        var project = await CreateAsync("SLOTS");
        Guid Named(string name) => project.Agents.Single(a => a.Name == name).Id;
        var plan = project.Phases.Single(p => p.Name == "Plan");
        var review = project.Phases.Single(p => p.Name == "Review");
        using var bea = await sofa.BeaSignedInAsync(Cancellation);

        using var lowered = await bea.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/SLOTS/phases/Plan", new
        {
            castAgentId = plan.CastAgentId, gate = plan.Gate, sandbox = plan.Sandbox,
            panel = new[] { Named("Simplest Planner"), Named("Experience Planner") }, discussionRounds = 0,
        }, Cancellation);
        using var added = await bea.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/SLOTS/phases/Review", new
        {
            castAgentId = review.CastAgentId, gate = review.Gate, sandbox = review.Sandbox,
            panel = review.Panel.Append(Named("Security Reviewer")), fixRounds = 3,
        }, Cancellation);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        var readAgain = await ProjectAsync(ada, "SLOTS");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (lowered.StatusCode, added.StatusCode));
        var planAgain = readAgain.Phases.Single(p => p.Name == "Plan");
        Assert.Equal([Named("Simplest Planner"), Named("Experience Planner")], planAgain.Panel);
        Assert.Equal((0, (int?)null), (planAgain.DiscussionRounds, planAgain.FixRounds));
        var reviewAgain = readAgain.Phases.Single(p => p.Name == "Review");
        Assert.Equal(["Correctness Reviewer", "Standards Reviewer", "Security Reviewer"],
            reviewAgain.Panel.Select(id => readAgain.Agents.Single(a => a.Id == id).Name));
        Assert.Equal(((int?)null, 3), (reviewAgain.DiscussionRounds, reviewAgain.FixRounds));
        Assert.Equal((2, (int?)null), (project.Phases.Single(p => p.Name == "Plan").DiscussionRounds, project.Phases.Single(p => p.Name == "Spec").FixRounds));
    }

    [Fact]
    public async Task A_Panel_lowered_to_one_Agent_is_refused_and_keeps_its_cast()
    {
        var project = await CreateAsync("ONEPLAN");
        var plan = project.Phases.Single(p => p.Name == "Plan");
        using var ada = await sofa.AdaSignedInAsync(Cancellation);

        using var response = await ada.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/ONEPLAN/phases/Plan", new
        {
            castAgentId = plan.CastAgentId, gate = plan.Gate, sandbox = plan.Sandbox, panel = plan.Panel.Take(1),
        }, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("A Panel keeps at least two Agents.", await ProblemOf(response));
        Assert.Equal(plan.Panel, (await ProjectAsync(ada, "ONEPLAN")).Phases.Single(p => p.Name == "Plan").Panel);
    }

    [Fact]
    public async Task A_Phase_casts_only_its_own_Projects_Agents()
    {
        var demo = await TheDemoProjectAsync();
        await CreateAsync("OTHER");
        using var ada = await sofa.AdaSignedInAsync(Cancellation);

        using var response = await ada.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/OTHER/phases/Spec",
            new { castAgentId = demo.Agents[0].Id, gate = "Approve", sandbox = "ReadOnly" }, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_non_Admin_cannot_create_a_Project_or_change_a_binding()
    {
        await TheDemoProjectAsync();
        using var bea = await sofa.BeaSignedInAsync(Cancellation);
        var api = await WorkspaceApiAsync();

        using var creating = await bea.PostAsJsonAsync($"{api}/projects", await NewProjectAsync("BEA", "Bea's"), Cancellation);
        using var binding = await bea.SendAsync(HttpMethod.Put, $"{api}/projects/DEMO/binding",
            await BindingToAsync(["acme/demo", "acme/web"]), Cancellation);
        using var repositories = await bea.GetWithTokenAsync($"{api}/connections/{await ConnectionAsync()}/repositories", Cancellation);
        using var ada = await sofa.AdaSignedInAsync(Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, creating.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, binding.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, repositories.StatusCode);
        Assert.Equal(["acme/demo"], (await ProjectAsync(ada, "DEMO")).Code.Repositories);
    }

    [Fact]
    public async Task An_Admin_binds_a_Project_to_more_Repositories_the_Connection_reaches()
    {
        await CreateAsync("BIND");
        using var ada = await sofa.AdaSignedInAsync(Cancellation);

        using var repositories = await ada.GetWithTokenAsync(
            $"{await WorkspaceApiAsync()}/connections/{await ConnectionAsync()}/repositories", Cancellation);
        using var bound = await ada.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/BIND/binding",
            await BindingToAsync(["acme/demo", "ACME/WEB"]), Cancellation);

        Assert.Equal(FakeGitHub.Repositories.Select(r => r.FullName).Order(),
            (await repositories.Content.ReadFromJsonAsync<List<Repository>>(Cancellation))!.Select(r => r.FullName));
        Assert.Equal(HttpStatusCode.OK, bound.StatusCode);
        Assert.Equal(["acme/demo", "acme/web"], (await bound.Content.ReadFromJsonAsync<Project>(Cancellation))!.Code.Repositories);
    }

    [Fact]
    public async Task A_Repository_the_Connection_does_not_reach_is_refused()
    {
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        var project = await NewProjectAsync("SECRET", "Secret", requestRepository: "someone-else/secret");

        using var response = await ada.PostAsJsonAsync($"{await WorkspaceApiAsync()}/projects", project, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("doesn't reach someone-else/secret", await ProblemOf(response));
    }

    [Fact]
    public async Task A_Projects_default_Agents_are_actors_Identity_issues_Run_tokens_for()
    {
        var lead = (await TheDemoProjectAsync()).Agents.Single(a => a.Role == "Lead");
        using var execution = sofa.CreateHttpClient(SofaServices.Execution);

        var issued = await EventuallyAsync(async () =>
        {
            using var response = await execution.PostAsJsonAsync("/diagnostics/run-tokens", new { agentId = lead.Id }, Cancellation);
            return response.StatusCode == HttpStatusCode.OK ? response.StatusCode : (HttpStatusCode?)null;
        });

        Assert.Equal(HttpStatusCode.OK, issued);
    }

    [Fact]
    public async Task A_new_Project_names_preview_its_Preview_environment_and_an_Admin_changes_it_or_leaves_it_empty_for_none_which_Code_hears()
    {
        var created = await CreateAsync("PRVENV");
        using var ada = await sofa.AdaSignedInAsync(Cancellation);

        using var renamed = await ada.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/PRVENV/preview-environment",
            new { environment = " pr-previews " }, Cancellation);
        await CodeKeepsAsync(created.Id, "pr-previews");
        using var cleared = await ada.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/PRVENV/preview-environment",
            new { environment = "" }, Cancellation);
        await CodeKeepsAsync(created.Id, "(none)");
        using var tooLong = await ada.SendAsync(HttpMethod.Put, $"{await WorkspaceApiAsync()}/projects/PRVENV/preview-environment",
            new { environment = new string('p', 256) }, Cancellation);

        Assert.Equal("preview", created.PreviewEnvironment);
        Assert.Equal("pr-previews", (await renamed.Content.ReadFromJsonAsync<Project>(Cancellation))!.PreviewEnvironment);
        Assert.Null((await cleared.Content.ReadFromJsonAsync<Project>(Cancellation))!.PreviewEnvironment);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    public async Task Nobody_outside_the_Workspace_reads_its_Projects()
    {
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var gateway = sofa.CreateHttpClient(SofaServices.AppGateway);

        using var elsewhere = await ada.GetWithTokenAsync($"/api/workspaces/{Guid.NewGuid()}/projects", Cancellation);
        using var anonymous = await gateway.GetAsync($"{await WorkspaceApiAsync()}/projects", Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, elsewhere.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private Task<string> CodeKeepsAsync(Guid projectId, string environment) =>
        EventuallyAsync(async () => await sofa.Database.ScalarAsync<string>(
            "select coalesce(preview_environment, '(none)') from code.bindings where project_id = @id", ("id", projectId)) is var kept && kept == environment
            ? kept
            : null);

    private async Task<Project> TheDemoProjectAsync() => (await sofa.TheDemoProject).Deserialize<Project>(JsonSerializerOptions.Web)!;

    private async Task<Project> CreateAsync(string key)
    {
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var created = await ada.PostAsJsonAsync($"{await WorkspaceApiAsync()}/projects",
            await NewProjectAsync(key, $"The {key} Project"), Cancellation);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<Project>(Cancellation))!;
    }

    private async Task<Project> ProjectAsync(WebClientSignIn user, string key)
    {
        using var response = await user.GetWithTokenAsync($"{await WorkspaceApiAsync()}/projects/{key}", Cancellation);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Project>(Cancellation))!;
    }

    private async Task<object> NewProjectAsync(string key, string name, string requestRepository = "acme/demo") =>
        new
        {
            key,
            name,
            binding = new
            {
                connectionId = await ConnectionAsync(),
                requestRepository,
                label = "sofa",
                codeRepositories = new[] { "acme/demo" },
            },
        };

    private async Task<object> BindingToAsync(string[] codeRepositories) =>
        new { connectionId = await ConnectionAsync(), requestRepository = "acme/demo", label = "sofa", codeRepositories };

    private async Task<Guid> ConnectionAsync() => (await sofa.TheConnection).ConnectionId;

    private async Task<string> WorkspaceApiAsync() => $"/api/workspaces/{(await sofa.SetUp).FirstUser.WorkspaceId}";

    private static async Task<string> ProblemOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Problem>(Cancellation))?.Title ?? "";

    private sealed record Problem(string? Title);

    private sealed record ProjectSummary(Guid Id, string Key, string Name, string RequestRepository, string RequestLabel);

    private sealed record Project(
        Guid Id, string Key, string Name, Binding Requests, CodeBinding Code, List<Phase> Phases, List<AgentOfProject> Agents,
        List<string> VendorOrder, string? PreviewEnvironment = null, string? ValidationMode = null);


    private sealed record Binding(Guid ConnectionId, string Repository, string Label);

    private sealed record CodeBinding(Guid ConnectionId, List<string> Repositories);

    private sealed record Phase(
        string Name, string Pattern, Guid CastAgentId, string Gate, string Sandbox, List<Guid> Panel, int? DiscussionRounds, int? FixRounds);

    private sealed record AgentOfProject(
        Guid Id, string Name, string Role, string Instructions, string Level, string? PinnedVendor);

    private sealed record Repository(string FullName, bool Private);
}
