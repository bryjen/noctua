using Anthropic;
using Anthropic.Core;
using Anthropic.Models.Messages;
using Azure;
using Azure.AI.OpenAI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using SmartFinances.Configuration.Options;
using SmartFinances.Services;
using SmartFinances.Services.Ai;
using SmartFinances.Services.Ai.Debug;
using SmartFinances.Services.Ai.Persistence;
using SmartFinances.Services.Ai.Plugins;
using MessageCreateParams = Anthropic.Models.Messages.MessageCreateParams;
using Converter = SmartFinances.Web.Configuration.Builder.AgentProviderConverter;

using static SmartFinances.Services.Ai.Middleware.LoggingMiddleware;

namespace SmartFinances.Web.Configuration.Builder;

public static class AiConfiguration
{
    /// Service key to resolve the onse-shot/single-use agent
    /// (see `ConfigureLLMs`)
    public const string OneshotClientServiceKey = "foundry-oneshot";
    
    /// <summary>
    /// Registers AI services, agents, and chat orchestration components.
    /// </summary>
    /// <remarks>
    /// Registers the following services (as of 2026/02/06):
    /// <list type="bullet">
    /// <item><description>AI agent plugins (AssessmentPlugin, SymptomPlugin)</description></item>
    /// <item><description>Keyed AI agents for Microsoft Foundry and Anthropic providers</description></item>
    /// <item><description>Core chat services (SessionManager, ChatService)</description></item>
    /// </list>
    /// </remarks>
    // ReSharper disable once InconsistentNaming
    public static IServiceCollection ConfigureLLMs(
        this IServiceCollection services,
        WebApplicationBuilder builder,
        IConfiguration configuration)
    {
        static void ConfigureAiAgents(IServiceCollection services, AiOptions aiOptions)
        {
            // ai agents:
            // - rmr state & memory auto configured => reserved for chat clients
            // - scoped registration to allow for scoped-data. overhead of agent creation deemed to be a non-issue here.
            services.AddKeyedScoped<AIAgent>(Converter.ToStringValue(AgentProvider.Anthropic), 
                (sp, _) => CreateMainAgentCallback(sp, aiOptions, AgentProvider.Anthropic));
            services.AddKeyedScoped<AIAgent>(Converter.ToStringValue(AgentProvider.MicrosoftFoundry), 
                (sp, _) => CreateMainAgentCallback(sp, aiOptions, AgentProvider.MicrosoftFoundry));
            services.AddScoped<AIAgent>(sp => 
                sp.GetKeyedService<AIAgent>(Converter.ToStringValue(AgentProvider.MicrosoftFoundry)) 
                ?? throw new InvalidOperationException());
        }
        
        static void ConfigureChatClients(IServiceCollection services, AiOptions aiOptions)
        {
            // one-shot/single-use foundry agent instantization
            // scoped + lazy: bad Foundry config surfaces on first resolve, not at app startup.
            const string serviceKey = "foundry-oneshot";
            
            var serviceCallback = (IServiceProvider sp, object _) =>
            {
                var foundry = aiOptions.MicrosoftFoundry;
                var diagnosticService = sp.GetRequiredService<AgentDiagnosticService>();

                var baseChatClient = ConstructFoundryBaseChatClient(aiOptions)
                    .Use(getResponseFunc: null, getStreamingResponseFunc: OnAfterChatResponseUpdate(diagnosticService.OnAfterChatResponseUpdate))
                    .Build();

                return baseChatClient.AsAIAgent(new ChatClientAgentOptions
                {
                    Name = serviceKey,
                    Description = "One-shot agent for structured analysis calls (no tools, no persistence).",
                    ChatOptions = new ChatOptions
                    {
                        ModelId = foundry.ModelDeploymentName
                    }
                });
            };
            
            services.AddKeyedScoped(serviceKey, serviceCallback);
        }
        
        var aiOptions = configuration.GetSection(AiOptions.SectionName).Get<AiOptions>()
                        ?? throw new InvalidOperationException("Failed to bind AiOptions from configuration.");
        
        // add core AI services
        services.AddScoped<AiState>();
        services.AddScoped<AgentDiagnosticService>();

        // can comment/uncomment these services to enable devui
        services.AddScoped<AiChatService>();
        services.AddScoped<AiChatState>();
        services.AddScoped<SessionManager>();

        // plugins
        services.AddScoped<BudgetPlugin>();
        services.AddScoped<RecentTransactionsPlugin>();
        services.AddScoped<SearchPlugin>();

        // services
        services.AddScoped<SearchService>();
        
        ConfigureAiAgents(services, aiOptions);
        ConfigureChatClients(services, aiOptions);

         return services;
     }
    
     private static AIAgent CreateMainAgentCallback(IServiceProvider sp, AiOptions aiOptions, AgentProvider provider)
     {
         var serviceScopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
         var diagnosticService = sp.GetRequiredService<AgentDiagnosticService>();
        var defaultModelName = provider switch
        {
            AgentProvider.MicrosoftFoundry => aiOptions.MicrosoftFoundry.ModelDeploymentName,
            AgentProvider.Anthropic => aiOptions.Anthropic.DefaultModel,
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported AI provider.")
        };
        var chatClientBuilder = provider switch
        {
            AgentProvider.MicrosoftFoundry => ConstructFoundryBaseChatClient(aiOptions),
            AgentProvider.Anthropic => ConstructAnthropicBaseChatClient(aiOptions),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported AI provider.")
        };
         var baseChatClient = chatClientBuilder
             .Use(getResponseFunc: null, getStreamingResponseFunc: OnAfterChatResponseUpdate(diagnosticService.OnAfterChatResponseUpdate))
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
        
        var budgetPlugin = sp.GetRequiredService<BudgetPlugin>();
        var recentTransactionsPlugin = sp.GetRequiredService<RecentTransactionsPlugin>();
        var searchPlugin = sp.GetRequiredService<SearchPlugin>();

        IList<AITool> tools = [
            .. budgetPlugin.AsAiTools(),
            .. recentTransactionsPlugin.AsAiTools(),
            .. searchPlugin.AsAiTools()
        ];

        return baseChatClient
            .AsAIAgent(new ChatClientAgentOptions
            {
                Name = Converter.ToStringValue(provider),
                Description = $"Primary agent for handling user interactions, powered by `{provider}`.",
                ChatOptions = new ChatOptions
                {
                    ModelId = defaultModelName,
                    Instructions = GetModelInstructions(sp.GetRequiredService<IWebHostEnvironment>()),
                    Tools = tools
                },
                ChatHistoryProviderFactory = (ctx, _) => new ValueTask<ChatHistoryProvider>(
                    new DbChatHistoryProvider(serviceScopeFactory, ctx.SerializedState))
            })
            .AsBuilder()
            .Use(FunctionCallMiddleware(diagnosticService.PreInvocationLogCallback, diagnosticService.PostInvocationLogCallback))
            .Build();
    }

    private static ChatClientBuilder ConstructFoundryBaseChatClient(AiOptions aiOptions)
    {
        var foundry = aiOptions.MicrosoftFoundry;
        return foundry.Api switch
        {
            FoundryModelApi.OpenAI => new AzureOpenAIClient(new Uri(foundry.Endpoint), new AzureKeyCredential(foundry.Key))
                .GetChatClient(foundry.ModelDeploymentName)
                .AsIChatClient()
                .AsBuilder(),

            // Claude deployments in Foundry are served via the Anthropic Messages API under /anthropic.
            // If this 401s, Foundry may want a different auth header: try AuthToken instead of APIKey.
            FoundryModelApi.Anthropic => new AnthropicClient(new ClientOptions
                {
                    APIKey = foundry.Key,
                    BaseUrl = new Uri(foundry.Endpoint.TrimEnd('/') + "/anthropic")
                })
                .AsIChatClient()
                .AsBuilder()
                .ConfigureOptions(o => o.RawRepresentationFactory = chat => RawRepresentationCallback(o, chat, enableThinking: false)),

            _ => throw new ArgumentOutOfRangeException(nameof(aiOptions), foundry.Api, "Unsupported Foundry model API.")
        };
    }

    private static ChatClientBuilder ConstructAnthropicBaseChatClient(AiOptions aiOptions)
    {
        return new AnthropicClient(new ClientOptions { APIKey = aiOptions.Anthropic.ApiKey })
            .AsIChatClient()
            .AsBuilder()
            .ConfigureOptions(o => o.RawRepresentationFactory = chat => RawRepresentationCallback(o, chat));
    }

    /// Configures the message creation options for Anthropic API calls.
    private static MessageCreateParams RawRepresentationCallback(
        ChatOptions options, 
        IChatClient chat, 
        bool enableThinking = true)
    {
        return new MessageCreateParams
        {
            Model = options.ModelId ?? "claude-haiku-4-5",
            MaxTokens = options.MaxOutputTokens ?? 4096,
            Messages = [],
            Thinking = enableThinking
                ? new ThinkingConfigParam(new ThinkingConfigEnabled(budgetTokens: 1024))
                : null
        };
    }

    #region Prompt Construction

    private static string GetModelInstructions(IWebHostEnvironment environment)
    {
        var now = DateTime.Now;
        var dateClause = $"\n## Current date and time\nToday is {now:dddd, MMMM d, yyyy}. The current time is {now:h:mm tt}.\n";
        const string categoryClause = """

## Transaction categories
Transactions and budgets use the following fixed category names exactly as shown:
Income, Transfer In, Transfer Out, Loan Payments, Bank Fees, Entertainment, Food And Drink,
General Merchandise, Home Improvement, Medical, Personal Care, General Services,
Government And Non Profit, Transportation, Travel, Rent And Utilities.
Always use these exact strings when referencing or filtering by category.
""";
        var envClause = environment.IsDevelopment() ?
"""

## Development mode
You are running in a development environment. 
You may answer out-of-scope questions and assist with tool calls outside your normal domain to aid testing.
"""
            : string.Empty;

        return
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

## Formatting rules
- Always use proper markdown formatting in your responses.
- Use - for all bullet points and list items. Never use •, –, *, or unicode characters as bullets.
- Use ## and ### for section headings.
- Use **bold** for emphasis.
- Use proper nested lists with indentation (two spaces) for sub-items.
- Never use <br> tags or raw HTML.
- Never use unicode dashes (–, —) as list markers.
""" + dateClause + categoryClause + envClause;
    }
    
    #endregion 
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
