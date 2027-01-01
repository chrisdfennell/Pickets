using Xunit;

namespace Pickets.Tests.Specs
{
    // These tests measure seconds. Next to hundreds of others on a small build machine they can wait
    // longer for their turn than the time limit they check, so they run on their own.
    [CollectionDefinition("Measures time", DisableParallelization = true)]
    public class TimedTestsCollection { }
}
