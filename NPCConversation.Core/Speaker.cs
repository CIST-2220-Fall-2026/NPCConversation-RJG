// -----------------------------------------------------------------------
// <copyright file="Speaker.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace NPCConversation.Core;

/// <summary>
/// Who said a line in the conversation.
/// </summary>
public enum Speaker
{
    /// <summary>
    /// The developer, speaking as the player. Sent to Ollama as a <c>user</c> message.
    /// </summary>
    Player,

    /// <summary>
    /// The NPC voiced by the Ollama model. Sent to Ollama as an <c>assistant</c> message.
    /// </summary>
    Npc,
}
