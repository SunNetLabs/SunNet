namespace SunNet.Engine;

/// <summary>The game is not as the mod knows it: another build, without what the mod needs of it.</summary>
/// <param name="message">What is wrong.</param>
public sealed class EngineException(string message) : Exception(message);
