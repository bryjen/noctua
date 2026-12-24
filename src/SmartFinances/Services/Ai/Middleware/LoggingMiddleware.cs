using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace SmartFinances.Services.Ai.Middleware;

public static class LoggingMiddleware
{
    // Note:
    // Three middleware layers in the Microsoft Agent Framework:
    // 1. Chat Client Middleware - Intercepts LLM requests/responses (IChatClient level)
    //    - Access: messages, options, raw ChatResponse with AIContent
    //    - Use for: logging, token tracking, message transformation
    // 2. Function Invocation Middleware - Intercepts tool calls before/after execution
    //    - Access: function name, arguments, result
    //    - Use for: logging calls, overriding results, approval workflows
    // 3. Agent Run Middleware - Wraps entire agent execution (agent-level)
    //    - Access: full message flow, session, options, AgentResponse
    //    - Use for: PII filtering, guardrails, lifecycle tracking

    // Function invocation middleware (2)
    public static Func<AIAgent, FunctionInvocationContext, Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>>, CancellationToken, ValueTask<object?>>
        FunctionCallMiddleware(
            Action<AIAgent, FunctionInvocationContext> preInvocationCallback,
            Action<AIAgent, FunctionInvocationContext, object?> postInvocationCallback) =>
        (agent, context, next, ct) => FunctionCallMiddlewareCore(agent, context, next, ct, preInvocationCallback, postInvocationCallback);

    // core method
    private static async ValueTask<object?> FunctionCallMiddlewareCore(
        AIAgent agent,
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
        CancellationToken cancellationToken,
        Action<AIAgent, FunctionInvocationContext> preInvocationCallback,
        Action<AIAgent, FunctionInvocationContext, object?> postInvocationCallback)
    {
        var startTime = DateTime.UtcNow;
        _ = Task.Run(() => preInvocationCallback(agent, context), CancellationToken.None);
        var result = await next(context, cancellationToken);
        var executionMs = (long)(DateTime.UtcNow - startTime).TotalMilliseconds;
        _ = Task.Run(() => postInvocationCallback(agent, context, result), CancellationToken.None);
        return result;
    }

    [Obsolete]
    private static void PreInvocationLogCallback(AIAgent agent, FunctionInvocationContext context)
    {
        Console.WriteLine($"\n>>> FUNCTION CALL: {context.Function.Name}");
        var args = context.Arguments;
        foreach (var kvp in args)
        {
            Console.WriteLine($"    {kvp.Key} = {kvp.Value}");
        }
    }

    [Obsolete]
    private static void PostInvocationLogCallback(AIAgent agent, FunctionInvocationContext context, object? result)
    {
        Console.WriteLine($"<<< FUNCTION RESULT: {context.Function.Name}");
        Console.WriteLine($"    Result = {result}\n");
    }


    // Chat client middleware (1)
    public static Func<IEnumerable<ChatMessage>, ChatOptions?, IChatClient, CancellationToken, IAsyncEnumerable<ChatResponseUpdate>>
        OnAfterChatResponseUpdate(Action<ChatResponseUpdate> updateDelegate) =>
        (messages, options, innerChatClient, cancellationToken) =>
            OnAfterChatResponseUpdateCore(messages, options, innerChatClient, cancellationToken, updateDelegate);

    // core method
    private static async IAsyncEnumerable<ChatResponseUpdate> OnAfterChatResponseUpdateCore(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options,
        IChatClient innerChatClient,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken,
        Action<ChatResponseUpdate> updateCallback)
    {
        await foreach (var update in innerChatClient.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            _ = Task.Run(() => updateCallback(update), CancellationToken.None);
            yield return update;
        }
    }


    [Obsolete]
    private static void LogAiContent(ChatResponseUpdate update)
    {
        update.Contents
            .Select(c => (c, ExtractContentText(c)))
            .ToList()
            .ForEach(c => Console.WriteLine($">> [{c.Item1.GetType().Name}] {c.Item2}"));
    }

    private static string ExtractContentText(AIContent content)
    {
        return content switch
        {
            TextContent tc => tc.Text ?? "",
            DataContent dc => dc.Data.ToString() ?? "",
            FunctionCallContent fc => $"Function: {fc.Name}, Args: {fc.Arguments}",
            FunctionResultContent frc => $"Result: {frc.Result}",
            TextReasoningContent trc => trc.Text ?? "",
            UsageContent uc => $"Input: {uc.Details.InputTokenCount}, Output: {uc.Details.OutputTokenCount}",
            ErrorContent ec => $"Error: {ec.Message}",
            _ => content.GetType().Name
        };
    }
}