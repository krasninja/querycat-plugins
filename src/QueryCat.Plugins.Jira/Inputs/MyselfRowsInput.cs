using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using RestSharp;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;
using QueryCat.Plugins.Jira.Utils;

namespace QueryCat.Plugins.Jira.Inputs;

/// <summary>
/// Current user.
/// </summary>
/// <remarks>
/// https://developer.atlassian.com/cloud/jira/platform/rest/v3/api-group-myself/#api-rest-api-3-myself-get.
/// </remarks>
internal sealed class MyselfRowsInput : AsyncEnumerableRowsInput<JsonNode>
{
    private readonly IExecutionThread _thread;

    private string _cloudId = string.Empty;

    private string _siteUrl = string.Empty;

    private MyselfRowsInput(IExecutionThread thread)
    {
        _thread = thread;
    }

    [SafeFunction]
    [Description("Get the current user and the Jira site.")]
    [FunctionSignature("jira_myself(): object<IRowsInput>")]
    public static VariantValue JiraMyselfFunction(IExecutionThread thread)
    {
        return VariantValue.CreateFromObject(new MyselfRowsInput(thread));
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("account_id", p => p.GetValueByPath("accountId").AsString, "The user account identifier.")
            .AddProperty("account_type", p => p.GetValueByPath("accountType").AsString, "The user account type.")
            .AddProperty("display_name", p => p.GetValueByPath("displayName").AsString, "The user name.")
            .AddProperty("email_address", p => p.GetValueByPath("emailAddress").AsString, "The user email. It can be hidden by the privacy settings.")
            .AddProperty("active", DataType.Boolean, p => p.GetValueByPath("active"), "Is the user active.")
            .AddProperty("time_zone", p => p.GetValueByPath("timeZone").AsString, "The user time zone.")
            .AddProperty("locale", p => p.GetValueByPath("locale").AsString, "The user locale.")
            .AddProperty("cloud_id", DataType.String,
                _ => string.IsNullOrEmpty(_cloudId) ? VariantValue.Null : new VariantValue(_cloudId),
                "The Jira Cloud site identifier. Available only with OAuth2 authorization.")
            .AddProperty("site_url", _ => _siteUrl, "The Jira site URL.");
    }

    /// <inheritdoc />
    protected override async IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        using var config = await General.GetConfigurationAsync(_thread, cancellationToken);
        _cloudId = config.CloudId;
        _siteUrl = config.BasePath;
        var list = fetcher.FetchOneAsync(
            async ct => (await config.Client.GetAsync(new RestRequest("myself"), ct)).ToJson(), cancellationToken);
        await foreach (var item in list)
        {
            yield return item;
        }
    }
}
