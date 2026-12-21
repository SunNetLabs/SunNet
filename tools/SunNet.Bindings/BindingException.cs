namespace SunNet.Bindings;

/// <summary>The header holds something the generator was not told how to write.</summary>
internal sealed class BindingException(string message) : Exception(message);
