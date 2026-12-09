using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Sofa.IntegrationTests;

public sealed class FakeGitHub : IAsyncDisposable
{
    public const long AppId = 4242;
    public const string AppSlug = "sofa-acme";
    public const string ClientId = "Iv23.fake-client";
    public const string Organisation = "acme";
    public const long InstallationId = 777;
    public const string ClientSecret = "fake-client-secret";
    public const string AppBot = $"{AppSlug}[bot]";

    public static readonly string InstallationToken = $"ghs_fake{InstallationId}{new string('0', 32)}";
    public const char CodeNamesItsAccount = ':';

    public static readonly GitHubAccountOnFake Ada = new(5001, "ada-gh", "Ada Lovelace", "ada@example.com");
    public static readonly GitHubAccountOnFake Bea = new(5002, "bea-gh", "Bea Kowalski", "bea@example.com");
    public static readonly GitHubAccountOnFake Mallory = new(5003, "mallory", "Mallory", "mallory@example.com");
    public static readonly GitHubAccountOnFake Carol = new(5004, "carol-gh", "Carol Shaw", "carol@example.com");
    public static readonly GitHubAccountOnFake Dave = new(5005, "dave-gh", "Dave", "dave@example.com");
    public static readonly GitHubAccountOnFake Erin = new(5006, "erin-gh", "Erin Catto", "erin@example.com");
    public static readonly GitHubAccountOnFake Fay = new(5007, "fay-gh", "Fay", "fay@example.com");
    public static readonly GitHubAccountOnFake Gus = new(5008, "gus-gh", "Gus", "gus@example.com");
    public static readonly GitHubAccountOnFake Hal = new(5009, "hal-gh", "Hal", "hal@example.com");
    public static readonly GitHubAccountOnFake Ida = new(5010, "ida-gh", "Ida", "ida@example.com");
    public static readonly GitHubAccountOnFake Jo = new(5011, "jo-gh", "Jo", "jo@example.com");
    public static readonly GitHubAccountOnFake Kim = new(5012, "kim-gh", "Kim", "kim@example.com");
    public static readonly GitHubAccountOnFake Lu = new(5013, "lu-gh", "Lu", "lu@example.com");
    public static readonly GitHubAccountOnFake Max = new(5014, "max-gh", "Max", "max@example.com");
    public static readonly GitHubAccountOnFake Nia = new(5015, "nia-gh", "Nia", "nia@example.com");
    public static readonly GitHubAccountOnFake Oz = new(5016, "oz-gh", "Oz", "oz@example.com");
    public static readonly GitHubAccountOnFake Pia = new(5017, "pia-gh", "Pia", "pia@example.com");
    public static readonly GitHubAccountOnFake Quinn = new(5018, "quinn-gh", "Quinn", "quinn@example.com");
    public static readonly GitHubAccountOnFake Rae = new(5019, "rae-gh", "Rae", "rae@example.com");
    public static readonly GitHubAccountOnFake Sam = new(5020, "sam-gh", "Sam", "sam@example.com");
    public static readonly GitHubAccountOnFake Lee = new(5021, "lee-gh", "Lee", "lee@example.com");
    public static readonly GitHubAccountOnFake Noa = new(5022, "noa-gh", "Noa", "noa@example.com");
    public static readonly GitHubAccountOnFake Uma = new(5023, "uma-gh", "Uma", "uma@example.com");
    public static readonly GitHubAccountOnFake Vic = new(5024, "vic-gh", "Vic", "vic@example.com");
    public static readonly GitHubAccountOnFake Wes = new(5025, "wes-gh", "Wes", "wes@example.com");
    public static readonly GitHubAccountOnFake Xan = new(5026, "xan-gh", "Xan", "xan@example.com");
    public static readonly GitHubAccountOnFake Yan = new(5027, "yan-gh", "Yan", "yan@example.com");
    public static readonly GitHubAccountOnFake Zoe = new(5028, "zoe-gh", "Zoe", "zoe@example.com");
    public static readonly GitHubAccountOnFake Ola = new(5029, "ola-gh", "Ola", "ola@example.com");
    public static readonly GitHubAccountOnFake Abe = new(5030, "abe-gh", "Abe", "abe@example.com");
    public static readonly GitHubAccountOnFake Bo = new(5031, "bo-gh", "Bo", "bo@example.com");
    public static readonly GitHubAccountOnFake Cy = new(5032, "cy-gh", "Cy", "cy@example.com");
    public static readonly GitHubAccountOnFake Di = new(5033, "di-gh", "Di", "di@example.com");
    public static readonly GitHubAccountOnFake Ed = new(5034, "ed-gh", "Ed", "ed@example.com");
    public static readonly GitHubAccountOnFake Fen = new(5035, "fen-gh", "Fen", "fen@example.com");
    public static readonly GitHubAccountOnFake Gil = new(5036, "gil-gh", "Gil", "gil@example.com");
    public static readonly GitHubAccountOnFake Ivo = new(5037, "ivo-gh", "Ivo", "ivo@example.com");
    public static readonly GitHubAccountOnFake Jun = new(5038, "jun-gh", "Jun", "jun@example.com");
    public static readonly GitHubAccountOnFake Kai = new(5039, "kai-gh", "Kai", "kai@example.com");
    public static readonly GitHubAccountOnFake Liv = new(5040, "liv-gh", "Liv", "liv@example.com");
    public static readonly GitHubAccountOnFake Mo = new(5041, "mo-gh", "Mo", "mo@example.com");
    public static readonly GitHubAccountOnFake Ana = new(5042, "ana-gh", "Ana", "ana@example.com");
    public static readonly GitHubAccountOnFake Ben = new(5043, "ben-gh", "Ben", "ben@example.com");
    public static readonly GitHubAccountOnFake Cal = new(5044, "cal-gh", "Cal", "cal@example.com");
    public static readonly GitHubAccountOnFake Dee = new(5045, "dee-gh", "Dee", "dee@example.com");
    public static readonly GitHubAccountOnFake Ines = new(5046, "ines-gh", "Ines", "ines@example.com");
    public static readonly GitHubAccountOnFake Jai = new(5047, "jai-gh", "Jai", "jai@example.com");
    public static readonly GitHubAccountOnFake Kit = new(5048, "kit-gh", "Kit", "kit@example.com");
    public static readonly GitHubAccountOnFake Lia = new(5049, "lia-gh", "Lia", "lia@example.com");
    public static readonly GitHubAccountOnFake Ned = new(5050, "ned-gh", "Ned", "ned@example.com");
    public static readonly GitHubAccountOnFake Ora = new(5051, "ora-gh", "Ora", "ora@example.com");
    public static readonly GitHubAccountOnFake Pax = new(5052, "pax-gh", "Pax", "pax@example.com");
    public static readonly GitHubAccountOnFake Rex = new(5053, "rex-gh", "Rex", "rex@example.com");
    public static readonly GitHubAccountOnFake Sol = new(5054, "sol-gh", "Sol", "sol@example.com");
    public static readonly GitHubAccountOnFake Tam = new(5055, "tam-gh", "Tam", "tam@example.com");
    public static readonly GitHubAccountOnFake Uli = new(5056, "uli-gh", "Uli", "uli@example.com");
    public static readonly GitHubAccountOnFake Val = new(5057, "val-gh", "Val", "val@example.com");
    public static readonly GitHubAccountOnFake Wim = new(5058, "wim-gh", "Wim", "wim@example.com");
    public static readonly GitHubAccountOnFake Xia = new(5059, "xia-gh", "Xia", "xia@example.com");
    public static readonly GitHubAccountOnFake Yul = new(5060, "yul-gh", "Yul", "yul@example.com");
    public static readonly GitHubAccountOnFake Zed = new(5061, "zed-gh", "Zed", "zed@example.com");
    public static readonly GitHubAccountOnFake Ari = new(5062, "ari-gh", "Ari", "ari@example.com");
    public static readonly GitHubAccountOnFake Bex = new(5063, "bex-gh", "Bex", "bex@example.com");
    public static readonly GitHubAccountOnFake Cid = new(5064, "cid-gh", "Cid", "cid@example.com");
    public static readonly GitHubAccountOnFake Dot = new(5065, "dot-gh", "Dot", "dot@example.com");
    public static readonly GitHubAccountOnFake Eli = new(5066, "eli-gh", "Eli", "eli@example.com");
    public static readonly GitHubAccountOnFake Fox = new(5067, "fox-gh", "Fox", "fox@example.com");
    public static readonly GitHubAccountOnFake Gia = new(5068, "gia-gh", "Gia", "gia@example.com");
    public static readonly GitHubAccountOnFake Hap = new(5069, "hap-gh", "Hap", "hap@example.com");
    public static readonly GitHubAccountOnFake Ivy = new(5070, "ivy-gh", "Ivy", "ivy@example.com");
    public static readonly GitHubAccountOnFake Jem = new(5071, "jem-gh", "Jem", "jem@example.com");
    public static readonly GitHubAccountOnFake Kes = new(5072, "kes-gh", "Kes", "kes@example.com");
    public static readonly GitHubAccountOnFake Lux = new(5073, "lux-gh", "Lux", "lux@example.com");
    public static readonly GitHubAccountOnFake Mel = new(5074, "mel-gh", "Mel", "mel@example.com");
    public static readonly GitHubAccountOnFake Nik = new(5075, "nik-gh", "Nik", "nik@example.com");
    public static readonly GitHubAccountOnFake Ott = new(5076, "ott-gh", "Ott", "ott@example.com");
    public static readonly GitHubAccountOnFake Pru = new(5077, "pru-gh", "Pru", "pru@example.com");
    public static readonly GitHubAccountOnFake Rio = new(5078, "rio-gh", "Rio", "rio@example.com");
    public static readonly GitHubAccountOnFake Sky = new(5079, "sky-gh", "Sky", "sky@example.com");
    public static readonly GitHubAccountOnFake Tia = new(5080, "tia-gh", "Tia", "tia@example.com");
    public static readonly GitHubAccountOnFake Ugo = new(5081, "ugo-gh", "Ugo", "ugo@example.com");
    public static readonly GitHubAccountOnFake Vin = new(5082, "vin-gh", "Vin", "vin@example.com");
    public static readonly GitHubAccountOnFake Wyn = new(5083, "wyn-gh", "Wyn", "wyn@example.com");
    public static readonly GitHubAccountOnFake Xu = new(5084, "xu-gh", "Xu", "xu@example.com");
    public static readonly GitHubAccountOnFake Yeo = new(5085, "yeo-gh", "Yeo", "yeo@example.com");
    public static readonly GitHubAccountOnFake Zia = new(5086, "zia-gh", "Zia", "zia@example.com");
    public static readonly GitHubAccountOnFake Aki = new(5087, "aki-gh", "Aki", "aki@example.com");
    public static readonly GitHubAccountOnFake Bly = new(5088, "bly-gh", "Bly", "bly@example.com");
    public static readonly GitHubAccountOnFake Cas = new(5089, "cas-gh", "Cas", "cas@example.com");
    public static readonly GitHubAccountOnFake Dax = new(5090, "dax-gh", "Dax", "dax@example.com");
    public static readonly GitHubAccountOnFake Emi = new(5091, "emi-gh", "Emi", "emi@example.com");
    public static readonly GitHubAccountOnFake Fia = new(5092, "fia-gh", "Fia", "fia@example.com");

    public const string MainHead = "abcabcabcabcabcabcabcabcabcabcabcabcabca";

    public static readonly RepositoryOnFake[] Repositories =
    [
        new("acme/demo", Private: false),
        new("acme/web", Private: true),
        new("acme/api", Private: true),
        new("acme/shop", Private: true),
        new("acme/valid", Private: true),
        new("acme/blocks", Private: true),
        new("acme/fixes", Private: true),
        new("acme/stacks", Private: true),
        new("acme/follow", Private: true),
        new("acme/knows", Private: true),
        new("acme/publish", Private: true),
        new("acme/moved", Private: true),
        new("acme/rules", Private: true),
    ];

    private readonly ConcurrentDictionary<long, GitHubAccountOnFake> _accounts =
        new(new[] { Ada, Bea, Mallory, Carol, Dave, Erin, Fay, Gus, Hal, Ida, Jo, Kim, Lu, Max, Nia, Oz, Pia, Quinn, Rae, Sam, Lee, Noa, Uma, Vic, Wes, Xan, Yan, Zoe, Ola, Abe, Bo, Cy, Di, Ed, Fen, Gil, Ivo, Jun, Kai, Liv, Mo, Ana, Ben, Cal, Dee, Ines, Jai, Kit, Lia, Ned, Ora, Pax, Rex, Sol, Tam, Uli, Val, Wim, Xia, Yul, Zed, Ari, Bex, Cid, Dot, Eli, Fox, Gia, Hap, Ivy, Jem, Kes, Lux, Mel, Nik, Ott, Pru, Rio, Sky, Tia, Ugo, Vin, Wyn, Xu, Yeo, Zia, Aki, Bly, Cas, Dax, Emi, Fia }.Select(account => KeyValuePair.Create(account.Id, account)));

    private readonly RSA _appKey = RSA.Create(2048);
    private readonly WebApplication _server;

    public string WebhookSecret { get; } = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(20));

    public string PrivateKeyPem => _appKey.ExportRSAPrivateKeyPem();

    public ConcurrentBag<string> ConvertedCodes { get; } = [];

    public ConcurrentBag<JsonElement> TokenRequests { get; } = [];

    public ConcurrentBag<long> Redelivered { get; } = [];

    public List<object> Deliveries { get; } = [];

    public Uri ApiAddress { get; private set; } = null!;

    public string WebAddress => ApiAddress.ToString();

    public ConcurrentBag<string> RedirectUris { get; } = [];

    public ConcurrentDictionary<long, CommentOnFake> Comments { get; } = new();

    public ConcurrentQueue<IssueChangeOnFake> IssueChanges { get; } = new();

    public ConcurrentQueue<RefChangeOnFake> RefChanges { get; } = new();

    public ConcurrentDictionary<(string Repository, long Number), PullRequestOnFake> PullRequests { get; } = new();

    public ConcurrentDictionary<(string Repository, long Number), IssueOnFake> Issues { get; } = new();

    public ConcurrentQueue<PullRequestOnFake> PullRequestsOpenedBySofa { get; } = new();

    public ConcurrentQueue<MergeAskedOnFake> MergesAsked { get; } = new();

    public ConcurrentQueue<BranchMergeOnFake> BranchMerges { get; } = new();

    public ConcurrentDictionary<(string Repository, string Branch), bool> BranchesConflictingWhenMerged { get; } = new();

    public DeploymentsOnFake Deployments { get; } = new();

    private readonly ConcurrentDictionary<(string Repository, string Branch), string> _branchHeads = new();

    private readonly ConcurrentDictionary<string, string> _mainHeads = new();

    private readonly ConcurrentDictionary<(string Repository, string Commit), IReadOnlyDictionary<string, string>> _files = new();

    private long _lastCommitToMain;

    public GitDataOnFake GitData { get; } = new();

    public ConcurrentDictionary<string, string> MergesRefusedIn { get; } = new();

    public ConcurrentQueue<ContentReadOnFake> ContentsRead { get; } = new();

    private long _lastOpenedPullRequestNumber = 70_000;

    private long _lastMergeCommit;

    public static string HeadOf(long pullRequest) => $"{pullRequest:D40}";

    public string HeadOfBranch(string repository, string branch) =>
        branch == "main" ? _mainHeads.GetValueOrDefault(repository, MainHead) : _branchHeads.GetValueOrDefault((repository, branch), MainHead);

    public string CommitToMain(string repository, IReadOnlyDictionary<string, string> files)
    {
        var commit = $"{Interlocked.Increment(ref _lastCommitToMain) + 800_000:D40}".Replace('0', 'c');
        _files[(repository, commit)] = files;
        _mainHeads[repository] = commit;
        return commit;
    }

    public string Merge(string repository, long number)
    {
        var mergeCommit = NextMergeCommit();
        var pull = PullRequests[(repository, number)];
        PullRequests[(repository, number)] = pull with { Merged = true, Closed = true, MergeCommitSha = mergeCommit };
        _branchHeads[(repository, pull.BaseBranch)] = mergeCommit;
        return mergeCommit;
    }

    public void PushBranch(string repository, string branch, string head) => _branchHeads[(repository, branch)] = head;

    public string MergeIntoMain(string repository, long number)
    {
        var mergeCommit = Merge(repository, number);
        var pull = PullRequests[(repository, number)];
        _files[(repository, mergeCommit)] = _files.GetValueOrDefault((repository, pull.HeadSha ?? ""), new Dictionary<string, string>());
        _mainHeads[repository] = mergeCommit;
        return mergeCommit;
    }

    public IReadOnlyDictionary<string, string> FilesAt(string repository, string commit) =>
        _files.GetValueOrDefault((repository, commit), new Dictionary<string, string>());

    private string NextMergeCommit() => $"{Interlocked.Increment(ref _lastMergeCommit) + 900_000:D40}".Replace('0', 'e');

    public Task<MergeAskedOnFake> MergeAskedAsync(string repository, long number) =>
        EventuallyAsync(() => Task.FromResult(MergesAsked.FirstOrDefault(m => m.Repository == repository && m.Number == number)));

    public ConcurrentDictionary<(string Repository, long Number), FiledIssueOnFake> FiledIssues { get; } = new();

    private long _lastFiledIssueNumber = 50_000;

    public IReadOnlyList<FiledIssueOnFake> FiledIssuesMentioning(string text) =>
        FiledIssues.Values.Where(i => i.Body.Contains(text, StringComparison.Ordinal)).OrderBy(i => i.Number).ToList();

    public void Write(string repository, long number, string title, string body) =>
        Issues[(repository, number)] = new IssueOnFake(title, body);

    private long _lastCommentId = 1_000_000;

    public long NextCommentId() => Interlocked.Increment(ref _lastCommentId);

    public IReadOnlyList<CommentOnFake> CommentsOn(string repository, long number) =>
        Comments.Values.Where(c => c.Repository == repository && c.Number == number).OrderBy(c => c.Id).ToList();

    public IReadOnlyList<string> ChangesOf(string repository, long number) =>
        IssueChanges.Where(c => c.Repository == repository && c.Number == number).Select(c => c.Change).ToList();

    public static string CodeFor(GitHubAccountOnFake account) => $"{account.Login}{CodeNamesItsAccount}{Guid.NewGuid():N}";

    private FakeGitHub()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        _server = builder.Build();

        _server.MapPost("/app-manifests/{code}/conversions", (string code) =>
        {
            ConvertedCodes.Add(code);
            return Results.Json(new
            {
                id = AppId,
                slug = AppSlug,
                name = "Sofa acme",
                html_url = $"{WebAddress}apps/{AppSlug}",
                client_id = ClientId,
                client_secret = ClientSecret,
                webhook_secret = WebhookSecret,
                pem = PrivateKeyPem,
                owner = new { login = Organisation, type = "Organization" },
            }, statusCode: StatusCodes.Status201Created);
        });

        _server.MapPost("/login/oauth/access_token", async (HttpRequest request) =>
        {
            var exchange = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            RedirectUris.Add(exchange.GetProperty("redirect_uri").GetString()!);
            var login = exchange.GetProperty("code").GetString()!.Split(CodeNamesItsAccount)[0];
            var fromTheApp = exchange.GetProperty("client_id").GetString() == ClientId
                && exchange.GetProperty("client_secret").GetString() == ClientSecret;
            return fromTheApp && AccountWithLogin(login) is { } account
                ? Results.Json(new { access_token = $"ghu_{account.Id}", token_type = "bearer" })
                : Results.Json(new { error = "bad_verification_code" });
        });

        _server.MapGet("/users/{login}", (string login) =>
            login.Equals(Organisation, StringComparison.OrdinalIgnoreCase)
                ? Results.Json(new { id = 9100, login = Organisation, type = "Organization" })
                : AccountWithLogin(login) is { } account
                    ? Results.Json(new { id = account.Id, login = account.Login, type = "User" })
                    : Results.NotFound());

        _server.MapGet("/user", (HttpRequest request) =>
            AccountOf(request) is { } account
                ? Results.Json(new { id = account.Id, login = account.Login, name = account.Name })
                : Results.Unauthorized());

        _server.MapGet("/user/emails", (HttpRequest request) =>
            AccountOf(request) is { } account
                ? Results.Json(new[]
                {
                    new { email = $"unverified-{account.VerifiedEmail}", primary = false, verified = false },
                    new { email = account.VerifiedEmail, primary = true, verified = true },
                })
                : Results.Unauthorized());

        _server.MapGet("/app/installations/{id:long}", (long id, HttpRequest request) =>
            !SignedByTheApp(request) ? Results.Unauthorized()
            : id != InstallationId ? Results.NotFound()
            : Results.Json(new
            {
                id,
                account = new { login = Organisation, type = "Organization" },
                suspended_at = (string?)null,
                permissions = new { metadata = "read", issues = "write", contents = "write", pull_requests = "write", deployments = "read", emails = "read" },
                events = new[] { "issues", "issue_comment", "pull_request", "push", "deployment_status" },
            }));

        _server.MapPost("/app/installations/{id:long}/access_tokens", async (long id, HttpRequest request) =>
        {
            if (!SignedByTheApp(request))
            {
                return Results.Unauthorized();
            }

            TokenRequests.Add(await JsonSerializer.DeserializeAsync<JsonElement>(request.Body));
            return Results.Json(new { token = InstallationToken, expires_at = DateTimeOffset.UtcNow.AddHours(1) },
                statusCode: StatusCodes.Status201Created);
        });

        _server.MapGet("/installation/repositories", (HttpRequest request) =>
            ByTheInstallation(request)
                ? Results.Json(new
                {
                    total_count = Repositories.Length,
                    repositories = Repositories.Select(repository => new { full_name = repository.FullName, @private = repository.Private }),
                })
                : Results.Unauthorized());

        _server.MapGet("/repos/{owner}/{repo}/issues/{number:long}", (string owner, string repo, long number, HttpRequest request) =>
            !ByTheInstallation(request) ? Results.Unauthorized()
            : Issues.TryGetValue(($"{owner}/{repo}", number), out var issue)
                ? Results.Json(new { number, title = issue.Title, body = issue.Body, state = "open", html_url = $"https://github.com/{owner}/{repo}/issues/{number}" })
                : Results.NotFound());

        _server.MapPost("/repos/{owner}/{repo}/issues", async (string owner, string repo, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var filing = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            var number = Interlocked.Increment(ref _lastFiledIssueNumber);
            var url = $"https://github.com/{owner}/{repo}/issues/{number}";
            var title = filing.GetProperty("title").GetString()!;
            var body = filing.TryGetProperty("body", out var given) ? given.GetString() ?? "" : "";
            var labels = filing.TryGetProperty("labels", out var labelled) ? labelled.EnumerateArray().Select(l => l.GetString()!).ToList() : [];
            Issues[($"{owner}/{repo}", number)] = new IssueOnFake(title, body);
            FiledIssues[($"{owner}/{repo}", number)] = new FiledIssueOnFake($"{owner}/{repo}", number, url, title, body, labels);
            return Results.Json(new { number, html_url = url, title, body }, statusCode: StatusCodes.Status201Created);
        });

        _server.MapPost("/repos/{owner}/{repo}/issues/{number:long}/comments", async (string owner, string repo, long number, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var body = (await JsonSerializer.DeserializeAsync<JsonElement>(request.Body)).GetProperty("body").GetString()!;
            var comment = new CommentOnFake(NextCommentId(), $"{owner}/{repo}", number, body, Edits: 0);
            Comments[comment.Id] = comment;
            return Results.Json(new { id = comment.Id, body }, statusCode: StatusCodes.Status201Created);
        });

        _server.MapMethods("/repos/{owner}/{repo}/issues/comments/{id:long}", ["PATCH"], async (long id, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            if (!Comments.TryGetValue(id, out var comment))
            {
                return Results.NotFound();
            }

            var body = (await JsonSerializer.DeserializeAsync<JsonElement>(request.Body)).GetProperty("body").GetString()!;
            Comments[id] = comment with { Body = body, Edits = comment.Edits + 1 };
            return Results.Json(new { id, body });
        });

        _server.MapPost("/repos/{owner}/{repo}/issues/{number:long}/labels", async (string owner, string repo, long number, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var labels = (await JsonSerializer.DeserializeAsync<JsonElement>(request.Body)).GetProperty("labels")
                .EnumerateArray().Select(label => label.GetString()!).ToList();
            foreach (var label in labels)
            {
                IssueChanges.Enqueue(new IssueChangeOnFake($"{owner}/{repo}", number, $"+{label}"));
            }

            return Results.Json(labels.Select(name => new { name }));
        });

        _server.MapDelete("/repos/{owner}/{repo}/issues/{number:long}/labels/{name}", (string owner, string repo, long number, string name, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            IssueChanges.Enqueue(new IssueChangeOnFake($"{owner}/{repo}", number, $"-{name}"));
            return Results.Json(Array.Empty<object>());
        });

        _server.MapMethods("/repos/{owner}/{repo}/issues/{number:long}", ["PATCH"], async (string owner, string repo, long number, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var change = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            IssueChanges.Enqueue(new IssueChangeOnFake($"{owner}/{repo}", number,
                $"{change.GetProperty("state").GetString()} as {change.GetProperty("state_reason").GetString()}"));
            return Results.Json(new { number, state = change.GetProperty("state").GetString() });
        });

        _server.MapGet("/app/hook/deliveries", (HttpRequest request) =>
        {
            if (!SignedByTheApp(request))
            {
                return Results.Unauthorized();
            }

            lock (Deliveries)
            {
                return Results.Json(Deliveries.ToList());
            }
        });

        _server.MapPost("/app/hook/deliveries/{id:long}/attempts", (long id, HttpRequest request) =>
        {
            if (!SignedByTheApp(request))
            {
                return Results.Unauthorized();
            }

            Redelivered.Add(id);
            return Results.Accepted();
        });
    }

    private void ServeRefsAndPullRequests()
    {
        _server.MapGet("/repos/{owner}/{repo}/pulls/{number:long}", (string owner, string repo, long number, HttpRequest request) =>
            !ByTheInstallation(request) ? Results.Unauthorized()
            : PullRequests.TryGetValue(($"{owner}/{repo}", number), out var pull)
                && (pull.NotWorkedOutFor <= 0 || PullRequests.TryUpdate(($"{owner}/{repo}", number), pull with { NotWorkedOutFor = pull.NotWorkedOutFor - 1 }, pull))
                ? Results.Json(new
                {
                    number,
                    title = pull.Title,
                    html_url = $"https://github.com/{owner}/{repo}/pull/{number}",
                    state = pull.Merged || pull.Closed ? "closed" : "open",
                    merged = pull.Merged,
                    mergeable = pull.Merged || pull.Closed || pull.NotWorkedOutFor > 0 ? (bool?)null : pull.Mergeable,
                    head = new { @ref = pull.HeadBranch, sha = pull.HeadSha },
                    @base = new { @ref = pull.BaseBranch, repo = new { default_branch = "main" } },
                    merge_commit_sha = pull.MergeCommitSha,
                    body = pull.Body,
                    created_at = DateTimeOffset.UtcNow.AddHours(-1),
                    closed_at = pull.Merged || pull.Closed ? DateTimeOffset.UtcNow : (DateTimeOffset?)null,
                })
                : Results.NotFound());

        _server.MapPatch("/repos/{owner}/{repo}/pulls/{number:long}", async (string owner, string repo, long number, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var editing = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            if (!PullRequests.TryGetValue(($"{owner}/{repo}", number), out var pull))
            {
                return Results.NotFound();
            }

            PullRequests[($"{owner}/{repo}", number)] = pull with
            {
                Body = editing.TryGetProperty("body", out var body) ? body.GetString() ?? "" : pull.Body,
                Closed = pull.Closed || (editing.TryGetProperty("state", out var state) && state.GetString() == "closed"),
            };
            return Results.Json(new { number });
        });

        _server.MapMethods("/repos/{owner}/{repo}/git/refs/{**name}", ["PATCH", "DELETE"], async (string owner, string repo, string name, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var body = request.Method == "PATCH" ? await new StreamReader(request.Body).ReadToEndAsync() : "";
            RefChanges.Enqueue(new RefChangeOnFake($"{owner}/{repo}", $"refs/{name}", request.Method, body));
            return request.Method == "PATCH" ? Results.Json(new { @ref = $"refs/{name}" }) : Results.NoContent();
        });

        _server.MapPost("/repos/{owner}/{repo}/git/refs", async (string owner, string repo, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var body = await new StreamReader(request.Body).ReadToEndAsync();
            var made = JsonDocument.Parse(body).RootElement;
            var created = made.GetProperty("ref").GetString()!;
            RefChanges.Enqueue(new RefChangeOnFake($"{owner}/{repo}", created, "POST", body));
            if (created.StartsWith("refs/heads/", StringComparison.Ordinal))
            {
                _branchHeads[($"{owner}/{repo}", created["refs/heads/".Length..])] = made.GetProperty("sha").GetString()!;
            }

            return Results.Json(new { @ref = created }, statusCode: StatusCodes.Status201Created);
        });

        _server.MapGet("/repos/{owner}/{repo}", (string owner, string repo, HttpRequest request) =>
            ByTheInstallation(request)
                ? Results.Json(new { full_name = $"{owner}/{repo}", default_branch = "main" })
                : Results.Unauthorized());

        _server.MapGet("/repos/{owner}/{repo}/git/ref/heads/{**branch}", (string owner, string repo, string branch, HttpRequest request) =>
            !ByTheInstallation(request) ? Results.Unauthorized()
            : branch == "main" || _branchHeads.ContainsKey(($"{owner}/{repo}", branch))
                ? Results.Json(new { @ref = $"refs/heads/{branch}", @object = new { sha = HeadOfBranch($"{owner}/{repo}", branch), type = "commit" } })
                : Results.NotFound());

        _server.MapGet("/repos/{owner}/{repo}/contents/{**path}", (string owner, string repo, string path, [FromQuery(Name = "ref")] string? at, HttpRequest request) =>
            ByTheInstallation(request) ? ContentsAt($"{owner}/{repo}", path, at ?? HeadOfBranch($"{owner}/{repo}", "main")) : Results.Unauthorized());

        _server.MapPost("/repos/{owner}/{repo}/pulls", async (string owner, string repo, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var opening = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            var number = Interlocked.Increment(ref _lastOpenedPullRequestNumber);
            var head = opening.GetProperty("head").GetString()!;
            var pull = new PullRequestOnFake(opening.GetProperty("title").GetString()!, head, false, false, opening.GetProperty("base").GetString()!,
                HeadSha: HeadOfBranch($"{owner}/{repo}", head), Number: number, Url: $"https://github.com/{owner}/{repo}/pull/{number}",
                Body: opening.TryGetProperty("body", out var body) ? body.GetString() ?? "" : "");
            PullRequests[($"{owner}/{repo}", number)] = pull;
            PullRequestsOpenedBySofa.Enqueue(pull);
            return Results.Json(new
            {
                number,
                title = pull.Title,
                html_url = pull.Url,
                state = "open",
                merged = false,
                head = new { @ref = pull.HeadBranch, sha = pull.HeadSha },
                @base = new { @ref = pull.BaseBranch, repo = new { default_branch = "main" } },
                created_at = DateTimeOffset.UtcNow,
            }, statusCode: StatusCodes.Status201Created);
        });

        _server.MapPost("/repos/{owner}/{repo}/merges", async (string owner, string repo, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var merging = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            var repository = $"{owner}/{repo}";
            var into = merging.GetProperty("base").GetString()!;
            var branch = merging.GetProperty("head").GetString()!;
            if (BranchesConflictingWhenMerged.ContainsKey((repository, branch)))
            {
                BranchMerges.Enqueue(new BranchMergeOnFake(repository, into, branch, null));
                return Results.Json(new { message = "Merge conflict" }, statusCode: StatusCodes.Status409Conflict);
            }

            var commit = NextMergeCommit();
            _branchHeads[(repository, into)] = commit;
            BranchMerges.Enqueue(new BranchMergeOnFake(repository, into, branch, commit));
            return Results.Json(new { sha = commit }, statusCode: StatusCodes.Status201Created);
        });

        _server.MapPut("/repos/{owner}/{repo}/pulls/{number:long}/merge-async", async (string owner, string repo, long number, HttpRequest request) =>
        {
            if (!ByTheInstallation(request))
            {
                return Results.Unauthorized();
            }

            var asking = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
            if (!PullRequests.TryGetValue(($"{owner}/{repo}", number), out var pull))
            {
                return Results.NotFound();
            }

            MergesAsked.Enqueue(new MergeAskedOnFake($"{owner}/{repo}", number,
                asking.TryGetProperty("sha", out var sha) ? sha.GetString() : null,
                asking.TryGetProperty("merge_action", out var action) ? action.GetString() : null));
            if (MergesRefusedIn.TryGetValue($"{owner}/{repo}", out var refusal))
            {
                return Results.Json(new { message = refusal }, statusCode: StatusCodes.Status405MethodNotAllowed);
            }

            return pull.Merged
                ? Results.Json(new { id = Guid.NewGuid(), status = "merged" })
                : Results.Json(new { id = Guid.NewGuid(), status = "pending" }, statusCode: StatusCodes.Status202Accepted);
        });
    }

    public static async Task<FakeGitHub> Start(CancellationToken cancellation)
    {
        var gitHub = new FakeGitHub();
        gitHub.ServeRefsAndPullRequests();
        gitHub.Deployments.Serve(gitHub._server, ByTheInstallation);
        gitHub.GitData.Serve(gitHub._server, ByTheInstallation, gitHub.FilesAt, (repository, commit, files) => gitHub._files[(repository, commit)] = files);
        await gitHub._server.StartAsync(cancellation);
        var address = gitHub._server.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        gitHub.ApiAddress = new Uri(address.TrimEnd('/') + "/");
        return gitHub;
    }

    public void FailedToDeliver(long deliveryId, Guid guid)
    {
        lock (Deliveries)
        {
            Deliveries.Add(new
            {
                id = deliveryId,
                guid,
                delivered_at = DateTimeOffset.UtcNow,
                redelivery = false,
                status_code = 502,
                @event = "issues",
                action = "labeled",
            });
        }
    }

    private IResult ContentsAt(string repository, string path, string commit)
    {
        ContentsRead.Enqueue(new ContentReadOnFake(repository, path, commit));
        if (!_files.TryGetValue((repository, commit), out var files))
        {
            return Results.NotFound();
        }

        if (files.TryGetValue(path, out var text))
        {
            return Results.Json(new
            {
                type = "file", name = path.Split('/')[^1], path, encoding = "base64", content = Convert.ToBase64String(Encoding.UTF8.GetBytes(text)),
            });
        }

        var inside = files.Keys.Where(file => file.StartsWith($"{path}/", StringComparison.Ordinal))
            .Select(file => file[(path.Length + 1)..])
            .Select(rest => (Name: rest.Split('/')[0], Type: rest.Contains('/') ? "dir" : "file"))
            .Distinct()
            .Select(entry => new { type = entry.Type, name = entry.Name, path = $"{path}/{entry.Name}" })
            .ToList();
        return inside.Count == 0 ? Results.NotFound() : Results.Json(inside);
    }

    public string Sign(byte[] body) =>
        "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(WebhookSecret), body));

    public void Rename(GitHubAccountOnFake account, string newLogin) => _accounts[account.Id] = account with { Login = newLogin };

    private static bool ByTheInstallation(HttpRequest request) =>
        request.Headers.Authorization.ToString() == $"Bearer {InstallationToken}";

    private GitHubAccountOnFake? AccountWithLogin(string login) =>
        _accounts.Values.SingleOrDefault(account => account.Login.Equals(login, StringComparison.OrdinalIgnoreCase));

    private GitHubAccountOnFake? AccountOf(HttpRequest request) =>
        _accounts.Values.SingleOrDefault(account => request.Headers.Authorization.ToString() == $"Bearer ghu_{account.Id}");

    private bool SignedByTheApp(HttpRequest request)
    {
        var authorization = request.Headers.Authorization.ToString();
        if (!authorization.StartsWith("Bearer ", StringComparison.Ordinal))
        {
            return false;
        }

        var parts = authorization["Bearer ".Length..].Split('.');
        if (parts.Length != 3)
        {
            return false;
        }

        var signatureMatches = _appKey.VerifyData(
            Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), FromBase64Url(parts[2]),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var claims = JsonDocument.Parse(FromBase64Url(parts[1])).RootElement;
        return signatureMatches
            && claims.GetProperty("iss").GetString() == ClientId
            && claims.GetProperty("exp").GetInt64() > DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    private static byte[] FromBase64Url(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '='));
    }

    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        _appKey.Dispose();
    }
}
