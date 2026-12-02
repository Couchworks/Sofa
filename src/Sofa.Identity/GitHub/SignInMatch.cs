using Sofa.Identity.Users;

namespace Sofa.Identity.GitHub;

public sealed record SignInMatch(User User, User? AddedAndNeverSignedInToMergeIn);
