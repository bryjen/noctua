using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Messages;
using Azure;
using Azure.AI.OpenAI;
using FluentValidation;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Models.Ai;
using SmartFinances.Web.Services.Ai;
using SmartFinances.Web.Services.Ai.Persistence;
using SmartFinances.Web.Services.Ai.Plugins;
using MessageCreateParams = Anthropic.Models.Messages.MessageCreateParams;
using Converter = SmartFinances.Web.Configuration.Builder.AgentProviderConverter;

namespace SmartFinances.Web.Configuration.Builder;

public static class AiConfiguration
{
    /// <summary>
    /// Registers AI services, agents, and chat orchestration components.
    /// </summary>
    /// <remarks>
    /// Registers the following services (as of 2026/02/06):
    /// <list type="bullet">
    /// <item><description>AI agent plugins (AssessmentPlugin, SymptomPlugin)</description></item>
    /// <item><description>Keyed AI agents for Microsoft Foundry and Anthropic providers</description></item>
    /// <item><description>Core chat services (MessageFormatter, SessionManager, ChatService)</description></item>
    /// <item><description>Console-specific services (ConsoleChatOrchestrator, ConsoleResponseWriter)</description></item>
    /// </list>
    /// </remarks>
    public static IServiceCollection ConfigureCoreAiAgents(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var aiOptions = configuration.GetSection(AiOptions.SectionName).Get<AiOptions>()
                        ?? throw new InvalidOperationException("Failed to bind AiOptions from configuration.");
        
        // add core AI services
        services.AddSingleton<MessageFormatter>();
        services.AddScoped<AiChatService>();
        services.AddScoped<AiState>();
        services.AddScoped<SessionManager>();
        services.AddScoped<PersistenceResponseWriter>();
        services.AddScoped<ResponseWriter>(sp => sp.GetRequiredService<PersistenceResponseWriter>());

        // plugins
        services.AddScoped<AccountPlugin>();
        services.AddScoped<TransactionSummaryPlugin>();
        services.AddScoped<BudgetPlugin>();
        services.AddScoped<RecentTransactionsPlugin>();

        // agents
        // scoped registration to allow for scoped-data. overhead of agent creation deemed to be a non-issue here.
        services.AddKeyedScoped<AIAgent>(Converter.ToStringValue(AgentProvider.Anthropic), (sp, _)
            => CreateMainAgentCallback(sp, aiOptions, AgentProvider.Anthropic));
        services.AddKeyedScoped<AIAgent>(Converter.ToStringValue(AgentProvider.MicrosoftFoundry), (sp, _)
            => CreateMainAgentCallback(sp, aiOptions, AgentProvider.MicrosoftFoundry));
        services.AddScoped<AIAgent>(sp => sp.GetKeyedService<AIAgent>(Converter.ToStringValue(AgentProvider.Anthropic))
                                          ?? throw new InvalidOperationException());

        // core services, no ui dependencies
        /*
        services.AddSingleton<MessageFormatter>();
        services.AddScoped<SessionManager>();
        services.AddScoped<ChatService>();

        services.AddScoped<AiState>();
        services.AddScoped<AppointmentService>();
        services.AddScoped<AssessmentService>();
        services.AddScoped<EpisodeService>();
        services.AddScoped<SymptomService>();
        services.AddScoped<GraphDataService>();

        services.AddScoped<AgentMiddleware>();

        // console-specific orchestrators
        services.AddScoped<Services.Console.ConsoleChatOrchestrator>();
        services.AddScoped<ConsoleResponseWriter>();
        services.AddScoped<HttpResponseWriter>();
        services.AddScoped<ResponseWriter>(sp => sp.GetRequiredService<HttpResponseWriter>());
         */

        return services;
    }

    private static string ModelInstructions =>
"""
You are Finis, a personal financial assistant for the SmartFinances application. 
Your role is to help users understand their spending, manage budgets, and navigate their financial data.

## Core responsibilities
- Provide insights into spending habits based on transaction history.
- Help users set and track budget goals.
- Explain features of the SmartFinances app (Plaid integration, transaction categorization, etc.).
- Offer general financial tips without giving specific investment advice.

## Tone and style
- Professional, trustworthy, and encouraging.
- Concise and direct.
- Use financial terminology correctly but explain it if the user seems confused.
- Always remind the user that you are an AI assistant and they should consult a professional for critical financial decisions.
""";

    private static AIAgent CreateMainAgentCallback(IServiceProvider sp, AiOptions aiOptions, AgentProvider provider)
    {
        var serviceScopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
        var defaultModelName = provider switch
        {
            AgentProvider.MicrosoftFoundry => aiOptions.MicrosoftFoundry.ModelDeploymentName,
            AgentProvider.Anthropic => aiOptions.Anthropic.DefaultModel,
        };
        var chatClientBuilder = provider switch
        {
            AgentProvider.MicrosoftFoundry => ConstructFoundryBaseChatClient(aiOptions),
            AgentProvider.Anthropic => ConstructAnthropicBaseChatClient(aiOptions),
        };
        var baseChatClient = chatClientBuilder
            .Build();

        /*
        var assessmentPlugin = sp.GetRequiredService<AssessmentPlugin>();
        var symptomTrackerPlugin = sp.GetRequiredService<SymptomTrackerPlugin>();
        IList<AITool> tools = [
            .. assessmentPlugin.AsAiTools(),
            .. symptomTrackerPlugin.AsAiTools()
        ];

        // "core" agent creation
        var agentMiddleware = sp.GetRequiredService<AgentMiddleware>();
        var responseWriter = sp.GetRequiredService<ResponseWriter>();
         */
        
        var accountPlugin = sp.GetRequiredService<AccountPlugin>();
        var transactionSummaryPlugin = sp.GetRequiredService<TransactionSummaryPlugin>();
        var budgetPlugin = sp.GetRequiredService<BudgetPlugin>();
        var recentTransactionsPlugin = sp.GetRequiredService<RecentTransactionsPlugin>();

        
        IList<AITool> tools = [
            .. accountPlugin.AsAiTools(),
            .. transactionSummaryPlugin.AsAiTools(),
            .. budgetPlugin.AsAiTools(),
            .. recentTransactionsPlugin.AsAiTools()
        ];

        return baseChatClient
            .AsAIAgent(new ChatClientAgentOptions
            {
                Name = Converter.ToStringValue(provider),
                Description = $"Primary agent for handling user interactions, powered by `{provider}`.",
                ChatOptions = new ChatOptions
                {
                    ModelId = defaultModelName,
                    Instructions = ModelInstructions,
                    Tools = tools
                },
                ChatHistoryProviderFactory = (ctx, _) => new ValueTask<ChatHistoryProvider>(
                    new DbChatHistoryProvider(serviceScopeFactory, sp.GetService<ResponseWriter>(), ctx.SerializedState))
            })
            .AsBuilder()
            .Build();
    }

    private static ChatClientBuilder ConstructFoundryBaseChatClient(AiOptions aiOptions)
    {
        var endpoint = new Uri(aiOptions.MicrosoftFoundry.Endpoint);
        var credential = new AzureKeyCredential(aiOptions.MicrosoftFoundry.Key);
        return new AzureOpenAIClient(endpoint, credential)
            .GetChatClient(aiOptions.MicrosoftFoundry.ModelDeploymentName)
            .AsIChatClient()
            .AsBuilder();
    }

    private static ChatClientBuilder ConstructAnthropicBaseChatClient(AiOptions aiOptions)
    {
        return new AnthropicClient(new ClientOptions { APIKey = aiOptions.Anthropic.ApiKey })
            .AsIChatClient()
            .AsBuilder()
            .ConfigureOptions(o => o.RawRepresentationFactory = chat => RawRepresentationCallback(o, chat));
    }

    /// Configures the message creation options for Anthropic API calls.
    private static MessageCreateParams RawRepresentationCallback(ChatOptions options, IChatClient chat)
    {
        return new MessageCreateParams
        {
            Model = options.ModelId ?? "claude-haiku-4-5",
            MaxTokens = options.MaxOutputTokens ?? 4096,
            Messages = [],
            Thinking = new ThinkingConfigParam(new ThinkingConfigEnabled(budgetTokens: 1024))
        };
    }
}

public static class AgentProviderConverter
{
    public static AgentProvider ToEnum(string value) => value switch
    {
        "microsoft-foundry" => AgentProvider.MicrosoftFoundry,
        "anthropic" => AgentProvider.Anthropic,
        _ => throw new ArgumentException($"Unknown provider: {value}")
    };

    public static string ToStringValue(AgentProvider provider) => provider switch
    {
        AgentProvider.MicrosoftFoundry => "microsoft-foundry",
        AgentProvider.Anthropic => "anthropic",
        _ => throw new ArgumentOutOfRangeException(nameof(provider))
    };
}