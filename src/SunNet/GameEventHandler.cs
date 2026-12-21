namespace SunNet;

/// <summary>Hears of an event. The event is good for the call only.</summary>
/// <param name="e">What happened, and what may be changed of it.</param>
/// <typeparam name="TEvent">The event.</typeparam>
public delegate void GameEventHandler<in TEvent>(TEvent e)
    where TEvent : allows ref struct;
