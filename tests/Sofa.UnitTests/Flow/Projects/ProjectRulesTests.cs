using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;

namespace Sofa.UnitTests.Flow.Projects;

public class ProjectRulesTests
{
    private static readonly Guid Connection = Guid.NewGuid();

    [Theory]
    [InlineData("DEMO")]
    [InlineData("WEB2")]
    [InlineData("AB")]
    [InlineData("ABCDEFGHIJ")]
    public void A_key_is_letters_and_digits_starting_with_a_letter(string key)
    {
        Assert.Null(ProjectRules.KeyProblem(ProjectRules.NormalizeKey(key)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("D")]
    [InlineData("2FA")]
    [InlineData("DE-MO")]
    [InlineData("ABCDEFGHIJK")]
    public void A_key_that_breaks_the_rules_is_refused(string key)
    {
        Assert.NotNull(ProjectRules.KeyProblem(ProjectRules.NormalizeKey(key)));
    }

    [Fact]
    public void A_key_is_kept_in_capitals_without_surrounding_spaces()
    {
        Assert.Equal("DEMO", ProjectRules.NormalizeKey(" demo "));
    }

    [Fact]
    public void A_binding_names_a_Repository_and_a_label_for_Requests_and_Repositories_for_code()
    {
        Assert.Null(ProjectRules.BindingShapeProblem(
            new RequestProviderBinding(Connection, "acme/demo", "sofa"),
            new CodeProviderBinding(Connection, ["acme/demo", "acme/api"])));
    }

    [Fact]
    public void A_binding_without_code_Repositories_is_refused()
    {
        Assert.NotNull(ProjectRules.BindingShapeProblem(
            new RequestProviderBinding(Connection, "acme/demo", "sofa"), new CodeProviderBinding(Connection, [])));
    }

    [Fact]
    public void A_binding_naming_a_code_Repository_twice_is_refused()
    {
        Assert.NotNull(ProjectRules.BindingShapeProblem(
            new RequestProviderBinding(Connection, "acme/demo", "sofa"), new CodeProviderBinding(Connection, ["acme/demo", "ACME/demo"])));
    }

    [Theory]
    [InlineData("demo", "sofa")]
    [InlineData("acme/demo", "")]
    [InlineData("acme/demo/extra", "sofa")]
    public void A_binding_with_a_malformed_Repository_or_no_label_is_refused(string repository, string label)
    {
        Assert.NotNull(ProjectRules.BindingShapeProblem(
            new RequestProviderBinding(Connection, repository, label), new CodeProviderBinding(Connection, ["acme/demo"])));
    }

    [Fact]
    public void Repositories_are_kept_as_the_Connection_names_them()
    {
        var (requests, code, problem) = ProjectRules.AsTheConnectionsNameThem(
            new RequestProviderBinding(Connection, "ACME/Demo", " sofa "),
            new CodeProviderBinding(Connection, ["acme/DEMO"]),
            new Dictionary<Guid, IReadOnlyList<string>> { [Connection] = ["acme/demo", "acme/api"] });

        Assert.Null(problem);
        Assert.Equal(new RequestProviderBinding(Connection, "acme/demo", "sofa"), requests);
        Assert.Equal(["acme/demo"], code!.Repositories);
    }

    [Fact]
    public void A_Repository_the_Connection_does_not_reach_is_refused()
    {
        var (_, _, problem) = ProjectRules.AsTheConnectionsNameThem(
            new RequestProviderBinding(Connection, "acme/demo", "sofa"),
            new CodeProviderBinding(Connection, ["someone-else/secret"]),
            new Dictionary<Guid, IReadOnlyList<string>> { [Connection] = ["acme/demo"] });

        Assert.Equal("The Connection doesn't reach someone-else/secret.", problem);
    }

    [Fact]
    public void An_Agent_names_a_Level_and_may_pin_a_vendor()
    {
        Assert.Null(ProjectRules.AgentProblem("Lead the work.", Level.Hard, pinnedVendor: null));
        Assert.Null(ProjectRules.AgentProblem("Lead the work.", Level.Easy, Vendor.OpenAI));
    }

    [Fact]
    public void A_Level_or_vendor_Sofa_doesnt_know_is_refused()
    {
        Assert.NotNull(ProjectRules.AgentProblem("Lead the work.", (Level)7, pinnedVendor: null));
        Assert.NotNull(ProjectRules.AgentProblem("Lead the work.", Level.Hard, (Vendor)7));
    }

    [Fact]
    public void A_Projects_vendor_order_is_Anthropic_then_OpenAI_until_it_says_otherwise()
    {
        Assert.Equal([Vendor.Anthropic, Vendor.OpenAI], ProjectRules.VendorOrderOf([]));
    }

    [Fact]
    public void A_vendor_left_out_of_a_Projects_order_comes_after_those_it_names()
    {
        Assert.Equal([Vendor.OpenAI, Vendor.Anthropic], ProjectRules.VendorOrderOf([Vendor.OpenAI]));
    }

    [Fact]
    public void An_order_naming_a_vendor_twice_or_one_Sofa_doesnt_know_is_refused()
    {
        Assert.NotNull(ProjectRules.VendorOrderProblem([Vendor.OpenAI, Vendor.OpenAI]));
        Assert.NotNull(ProjectRules.VendorOrderProblem([(Vendor)7]));
        Assert.Null(ProjectRules.VendorOrderProblem([Vendor.OpenAI, Vendor.Anthropic]));
    }

    [Fact]
    public void A_Projects_package_hosts_are_kept_lower_case_trimmed_and_each_once()
    {
        var (hosts, problem) = ProjectRules.PackageHostsOf([" Registry.Example.COM ", "npm.pkg.github.com", "registry.example.com"]);

        Assert.Null(problem);
        Assert.Equal(["registry.example.com", "npm.pkg.github.com"], hosts);
    }

    [Theory]
    [InlineData("*.example.com")]
    [InlineData("localhost")]
    [InlineData("registry.example.com:8443")]
    [InlineData("https://registry.example.com")]
    [InlineData("registry..example.com")]
    [InlineData("-registry.example.com")]
    [InlineData("10.0.0.5")]
    [InlineData("")]
    public void A_package_host_is_an_exact_host_name_with_no_wildcard_port_scheme_or_address(string host)
    {
        Assert.NotNull(ProjectRules.PackageHostsOf([host]).Problem);
    }

    [Fact]
    public void A_Project_lists_at_most_twenty_package_hosts()
    {
        Assert.NotNull(ProjectRules.PackageHostsOf(Enumerable.Range(1, 21).Select(n => $"registry{n}.example.com").ToList()).Problem);
    }

    [Theory]
    [InlineData(" preview ", "preview")]
    [InlineData("Preview", "Preview")]
    [InlineData("pr-previews", "pr-previews")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void A_Preview_environment_is_named_as_on_GitHub_trimmed_and_none_when_left_empty(string? given, string? environment)
    {
        var (named, problem) = ProjectRules.PreviewEnvironmentOf(given);

        Assert.Null(problem);
        Assert.Equal(environment, named);
    }

    [Fact]
    public void A_Preview_environment_is_at_most_as_long_as_GitHub_allows()
    {
        Assert.NotNull(ProjectRules.PreviewEnvironmentOf(new string('p', 256)).Problem);
        Assert.Null(ProjectRules.PreviewEnvironmentOf(new string('p', 255)).Problem);
    }

    private static readonly CodeProviderBinding WebsCode = new(Connection, ["acme/web", "acme/api"]);

    private static readonly string[] Reached = ["acme/web", "acme/api", "acme/Docs"];

    private static SetKnowledge Knowledge(string? repository = null, string? folder = null, string? glossary = null, bool keeps = true) =>
        new(Guid.NewGuid(), "WEB", keeps, repository, folder, glossary);

    [Fact]
    public void Knowledge_left_blank_lives_in_the_Projects_first_code_Repository_in_docs_adr_and_CONTEXT_md()
    {
        var (binding, problem) = ProjectRules.KnowledgeOf(Knowledge(" ", "", null), WebsCode, Reached);

        Assert.Null(problem);
        Assert.Equal(new KnowledgeBinding(Connection, "acme/web", "docs/adr/", "CONTEXT.md"), binding);
    }

    [Fact]
    public void Knowledge_turned_off_is_no_binding_at_all()
    {
        Assert.Equal((null, null), ProjectRules.KnowledgeOf(Knowledge("acme/web", keeps: false), WebsCode, Reached));
    }

    [Fact]
    public void Knowledge_is_named_as_the_Connection_names_its_Repository_its_folder_ending_in_a_slash()
    {
        var (binding, problem) = ProjectRules.KnowledgeOf(Knowledge(" acme/docs ", " decisions ", " docs/GLOSSARY.md "), WebsCode, Reached);

        Assert.Null(problem);
        Assert.Equal(new KnowledgeBinding(Connection, "acme/Docs", "decisions/", "docs/GLOSSARY.md"), binding);
    }

    [Fact]
    public void Knowledge_in_a_Repository_the_Connection_doesnt_reach_is_refused()
    {
        Assert.Equal("The Connection doesn't reach acme/elsewhere.", ProjectRules.KnowledgeOf(Knowledge("acme/elsewhere"), WebsCode, Reached).Problem);
    }

    [Theory]
    [InlineData("not a repository", null, null)]
    [InlineData(null, "/docs/adr/", null)]
    [InlineData(null, "docs/../adr", null)]
    [InlineData(null, null, "docs/")]
    [InlineData(null, null, "./CONTEXT.md")]
    [InlineData(null, null, "/CONTEXT.md")]
    public void Knowledge_outside_a_Repository_or_its_paths_is_refused(string? repository, string? folder, string? glossary)
    {
        Assert.NotNull(ProjectRules.KnowledgeOf(Knowledge(repository, folder, glossary), WebsCode, Reached).Problem);
    }
}
