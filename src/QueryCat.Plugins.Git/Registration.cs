using QueryCat.Backend.Core.Functions;
using QueryCat.Plugins.Git.Functions;
using QueryCat.Plugins.Git.Inputs;

namespace QueryCat.Plugins.Git;

/// <summary>
/// The special registration class that is called by plugin loader.
/// </summary>
public static class Registration
{
    /// <summary>
    /// Register plugin functions.
    /// </summary>
    /// <param name="functionsManager">Functions manager.</param>
    public static void RegisterFunctions(IFunctionsManager functionsManager)
    {
        functionsManager.RegisterFunction(GitCommit.GitCommitFunction);
        functionsManager.RegisterFunction(GitCreateBranch.GitCreateBranchFunction);
        functionsManager.RegisterFunction(GitFetch.GitFetchFunction);
        functionsManager.RegisterFunction(GitPull.GitPullFunction);
        functionsManager.RegisterFunction(GitPush.GitPushFunction);
        functionsManager.RegisterFunction(GitRemoveBranch.GitRemoveBranchFunction);
        functionsManager.RegisterFunction(GitRefsRowsInput.GitRefsFunction);
        functionsManager.RegisterFunction(GitTagsRowsInput.GitTagsFunction);
        functionsManager.RegisterFunction(GitCommitsRowsInput.GitCommitsFunction);
    }
}
