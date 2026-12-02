using Sofa.Identity.Users;

namespace Sofa.Identity.GitHub;

public sealed record LinkMatch(User? AddedAndNeverSignedInToMergeIn, LinkRefusal? Refusal);
