using Sofa.Knowledge.Bindings;

namespace Sofa.Knowledge.Reading;

public static class ReadRules
{
    public static bool IsCurrent(HeadRead? read, KeptBinding binding) =>
        read is not null && ReadsTheSameFiles(read, binding) && read.ReadAtPush == binding.PushesSeen;

    public static bool ReadsTheSameFiles(HeadRead read, KeptBinding binding) =>
        read.Repository == binding.Repository && read.DecisionsFolder == binding.DecisionsFolder && read.GlossaryFile == binding.GlossaryFile;
}
