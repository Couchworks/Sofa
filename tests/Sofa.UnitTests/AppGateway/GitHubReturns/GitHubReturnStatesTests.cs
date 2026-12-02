using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.GitHubReturns;

namespace Sofa.UnitTests.AppGateway.GitHubReturns;

public class GitHubReturnStatesTests
{
    private static readonly SignedInAdmin Ada = new(Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void A_state_Sofa_signed_names_the_Admin_and_Workspace_who_started_it()
    {
        var states = StatesAt(Noon());

        var (state, minted) = states.Mint(GitHubReturnTo.Created, Ada);
        var read = states.Read(state, GitHubReturnTo.Created);

        Assert.Equal(minted, read);
        Assert.Equal((Ada.UserId, Ada.WorkspaceId), (read!.AdminUserId, read.WorkspaceId));
    }

    [Fact]
    public void A_state_changed_on_its_way_back_is_refused()
    {
        var states = StatesAt(Noon());
        var (state, _) = states.Mint(GitHubReturnTo.Installed, Ada);
        var otherwise = states.Mint(GitHubReturnTo.Installed, Ada with { WorkspaceId = Guid.NewGuid() }).State;

        var payloadOfAnother = otherwise.Split('.')[0] + "." + state.Split('.')[1];

        Assert.Null(states.Read(payloadOfAnother, GitHubReturnTo.Installed));
        Assert.Null(states.Read("made-up", GitHubReturnTo.Installed));
        Assert.Null(states.Read(null, GitHubReturnTo.Installed));
    }

    [Fact]
    public void A_state_signed_with_another_key_is_refused()
    {
        var (state, _) = StatesAt(Noon(), "another key of at least thirty-two characters").Mint(GitHubReturnTo.Created, Ada);

        Assert.Null(StatesAt(Noon()).Read(state, GitHubReturnTo.Created));
    }

    [Fact]
    public void A_state_for_creating_the_App_does_not_finish_an_installation()
    {
        var states = StatesAt(Noon());
        var (state, _) = states.Mint(GitHubReturnTo.Created, Ada);

        Assert.Null(states.Read(state, GitHubReturnTo.Installed));
    }

    [Fact]
    public void A_state_is_refused_once_it_has_expired()
    {
        var clock = Noon();
        var states = StatesAt(clock);
        var (state, _) = states.Mint(GitHubReturnTo.Created, Ada);

        clock.Advance(new GitHubReturnOptions().Lifetime + TimeSpan.FromSeconds(1));

        Assert.Null(states.Read(state, GitHubReturnTo.Created));
    }

    [Fact]
    public void Refuses_to_sign_without_a_long_enough_key()
    {
        var states = StatesAt(Noon(), "short");

        Assert.Throws<InvalidOperationException>(() => states.Mint(GitHubReturnTo.Created, Ada));
    }

    private static GitHubReturnStates StatesAt(FakeTimeProvider clock, string key = "a signing key of at least thirty-two characters") =>
        new(Options.Create(new GitHubReturnOptions { SigningKey = key }), clock);

    private static FakeTimeProvider Noon() => new(new DateTimeOffset(2026, 11, 27, 12, 0, 0, TimeSpan.Zero));
}
