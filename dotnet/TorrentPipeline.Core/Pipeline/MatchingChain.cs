namespace TorrentPipeline.Core.Pipeline;
using Matchers;
using Matchers.Base;

internal class MatchingChain
{
    internal static Matcher BuildChain(Matcher matcher, bool includeDefaultMatchers = true)
    {
        if (includeDefaultMatchers)
        {
            matcher.Then(BuildChain());
        }
        return matcher;
    }
    internal static Matcher BuildChain(string pattern)
    {
        // return just the normal chain for now will be generated from the pattern in the future
        return BuildChain();
    }
    internal static Matcher BuildChain()
    {
        var first = new RomanMatcher();

        first.Then(new OrdinalMatcher())
            .Then(new SxxEyyMatcher())
            .Then(new JellyfinMatcher()) // after SxxEyyMatcher because it would match the ' - ' as part of the series name
            .Then(new SxxMatcher())
            .Then(new StandardMatcher())
            .Then(new EmberMatcher())
            .Then(new CleoMatcher())
            .Then(new NoProviderMatcher());
        // StandardMatcher should be after matchers with a provider, as it is the most generic.
        // Due to it matching patterns without season data.

        return first;
    }
}