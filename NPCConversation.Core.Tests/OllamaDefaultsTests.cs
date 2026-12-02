// -----------------------------------------------------------------------
// <copyright file="OllamaDefaultsTests.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

namespace NPCConversation.Core.Tests;

/// <summary>
/// Tests for <see cref="OllamaDefaults"/>.
/// </summary>
public class OllamaDefaultsTests
{
    /// <summary>
    /// The endpoint must point at a local Ollama install on its standard port,
    /// because the MVP spec only supports Ollama on the same machine.
    /// </summary>
    [Fact]
    public void Endpoint_IsLocalOllamaDefaultPort()
    {
        Assert.Equal("http", OllamaDefaults.Endpoint.Scheme);
        Assert.True(OllamaDefaults.Endpoint.IsLoopback);
        Assert.Equal(11434, OllamaDefaults.Endpoint.Port);
    }
}
