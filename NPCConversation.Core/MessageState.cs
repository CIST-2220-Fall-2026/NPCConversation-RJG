// -----------------------------------------------------------------------
// <copyright file="MessageState.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace NPCConversation.Core;

/// <summary>
/// Where a conversation message is in its life cycle.
/// </summary>
public enum MessageState
{
    /// <summary>
    /// The message is finished. Player lines are always complete.
    /// </summary>
    Complete,

    /// <summary>
    /// An NPC reply that is still arriving from Ollama.
    /// </summary>
    Streaming,

    /// <summary>
    /// An NPC reply that failed part way. Its text holds whatever arrived
    /// before the failure, and <see cref="ConversationMessage.Error"/> says why.
    /// </summary>
    Error,
}
