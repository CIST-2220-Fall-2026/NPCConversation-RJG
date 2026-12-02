// -----------------------------------------------------------------------
// <copyright file="OllamaDefaults.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace NPCConversation.Core;

/// <summary>
/// Fixed connection settings for the Ollama server the app talks to.
/// </summary>
/// <remarks>
/// The MVP only supports Ollama running on the same machine, so the address
/// is a constant rather than a user setting. Keeping it in one place means a
/// configurable address can be added later without hunting through the app.
/// </remarks>
public static class OllamaDefaults
{
    /// <summary>
    /// The address Ollama listens on by default when installed locally.
    /// </summary>
    public static readonly Uri Endpoint = new("http://localhost:11434");
}
