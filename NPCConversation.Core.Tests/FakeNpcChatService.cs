// -----------------------------------------------------------------------
// <copyright file="FakeNpcChatService.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

using System.Runtime.CompilerServices;
using OllamaSharp.Models.Chat;

namespace NPCConversation.Core.Tests;

/// <summary>
/// A stand-in for Ollama that replies with fixed chunks and records what it was sent.
/// </summary>
internal sealed class FakeNpcChatService : INpcChatService
{
    /// <summary>
    /// Gets or sets the chunks returned for the next reply, in order.
    /// </summary>
    public IReadOnlyList<string> ReplyChunks { get; set; } = ["Hello", ", traveller."];

    /// <summary>
    /// Gets or sets an exception to throw after the reply chunks, to simulate a failure part way.
    /// </summary>
    public Exception? FailAfterChunks { get; set; }

    /// <summary>
    /// Gets the model name from each reply request, in order.
    /// </summary>
    public List<string> ModelsRequested { get; } = [];

    /// <summary>
    /// Gets the message list from each reply request, in order.
    /// </summary>
    public List<IReadOnlyList<Message>> RequestsReceived { get; } = [];

    /// <inheritdoc/>
    public Task<IReadOnlyList<string>> ListModelsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<string>>(["test-model"]);

    /// <inheritdoc/>
    public async IAsyncEnumerable<string> StreamReplyAsync(
        string model,
        IReadOnlyList<Message> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ModelsRequested.Add(model);
        RequestsReceived.Add(messages);

        foreach (var chunk in ReplyChunks)
        {
            await Task.Yield();
            yield return chunk;
        }

        if (FailAfterChunks is not null)
        {
            throw FailAfterChunks;
        }
    }
}
