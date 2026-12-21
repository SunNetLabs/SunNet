namespace SunNet;

/// <summary>The keys of the keyboard, by their place (SDL scancodes). Other numbers are keys too.</summary>
public enum Key
{
    /// <summary>No key.</summary>
    None = 0,

    /// <summary>The A key, by its place on an American keyboard.</summary>
    A = 4,

    /// <summary>The B key, by its place on an American keyboard.</summary>
    B = 5,

    /// <summary>The C key, by its place on an American keyboard.</summary>
    C = 6,

    /// <summary>The D key, by its place on an American keyboard.</summary>
    D = 7,

    /// <summary>The E key, by its place on an American keyboard.</summary>
    E = 8,

    /// <summary>The F key, by its place on an American keyboard.</summary>
    F = 9,

    /// <summary>The G key, by its place on an American keyboard.</summary>
    G = 10,

    /// <summary>The H key, by its place on an American keyboard.</summary>
    H = 11,

    /// <summary>The I key, by its place on an American keyboard.</summary>
    I = 12,

    /// <summary>The J key, by its place on an American keyboard.</summary>
    J = 13,

    /// <summary>The K key, by its place on an American keyboard.</summary>
    K = 14,

    /// <summary>The L key, by its place on an American keyboard.</summary>
    L = 15,

    /// <summary>The M key, by its place on an American keyboard.</summary>
    M = 16,

    /// <summary>The N key, by its place on an American keyboard.</summary>
    N = 17,

    /// <summary>The O key, by its place on an American keyboard.</summary>
    O = 18,

    /// <summary>The P key, by its place on an American keyboard.</summary>
    P = 19,

    /// <summary>The Q key, by its place on an American keyboard.</summary>
    Q = 20,

    /// <summary>The R key, by its place on an American keyboard.</summary>
    R = 21,

    /// <summary>The S key, by its place on an American keyboard.</summary>
    S = 22,

    /// <summary>The T key, by its place on an American keyboard.</summary>
    T = 23,

    /// <summary>The U key, by its place on an American keyboard.</summary>
    U = 24,

    /// <summary>The V key, by its place on an American keyboard.</summary>
    V = 25,

    /// <summary>The W key, by its place on an American keyboard.</summary>
    W = 26,

    /// <summary>The X key, by its place on an American keyboard.</summary>
    X = 27,

    /// <summary>The Y key, by its place on an American keyboard.</summary>
    Y = 28,

    /// <summary>The Z key, by its place on an American keyboard.</summary>
    Z = 29,

    /// <summary>1, above the letters.</summary>
    D1 = 30,

    /// <summary>2, above the letters.</summary>
    D2 = 31,

    /// <summary>3, above the letters.</summary>
    D3 = 32,

    /// <summary>4, above the letters.</summary>
    D4 = 33,

    /// <summary>5, above the letters.</summary>
    D5 = 34,

    /// <summary>6, above the letters.</summary>
    D6 = 35,

    /// <summary>7, above the letters.</summary>
    D7 = 36,

    /// <summary>8, above the letters.</summary>
    D8 = 37,

    /// <summary>9, above the letters.</summary>
    D9 = 38,

    /// <summary>0, above the letters.</summary>
    D0 = 39,

    /// <summary>Enter.</summary>
    Enter = 40,

    /// <summary>Escape.</summary>
    Escape = 41,

    /// <summary>Backspace.</summary>
    Backspace = 42,

    /// <summary>Tab.</summary>
    Tab = 43,

    /// <summary>The space bar.</summary>
    Space = 44,

    /// <summary>Minus.</summary>
    Minus = 45,

    /// <summary>Equals.</summary>
    Equals = 46,

    /// <summary>Left bracket.</summary>
    LeftBracket = 47,

    /// <summary>Right bracket.</summary>
    RightBracket = 48,

    /// <summary>Backslash.</summary>
    Backslash = 49,

    /// <summary>Semicolon.</summary>
    Semicolon = 51,

    /// <summary>Apostrophe.</summary>
    Apostrophe = 52,

    /// <summary>Backtick.</summary>
    Backtick = 53,

    /// <summary>Comma.</summary>
    Comma = 54,

    /// <summary>Period.</summary>
    Period = 55,

    /// <summary>Slash.</summary>
    Slash = 56,

    /// <summary>Caps Lock.</summary>
    CapsLock = 57,

    /// <summary>F1.</summary>
    F1 = 58,

    /// <summary>F2.</summary>
    F2 = 59,

    /// <summary>F3.</summary>
    F3 = 60,

    /// <summary>F4.</summary>
    F4 = 61,

    /// <summary>F5.</summary>
    F5 = 62,

    /// <summary>F6.</summary>
    F6 = 63,

    /// <summary>F7.</summary>
    F7 = 64,

    /// <summary>F8.</summary>
    F8 = 65,

    /// <summary>F9.</summary>
    F9 = 66,

    /// <summary>F10.</summary>
    F10 = 67,

    /// <summary>F11.</summary>
    F11 = 68,

    /// <summary>F12.</summary>
    F12 = 69,

    /// <summary>Print Screen.</summary>
    PrintScreen = 70,

    /// <summary>Scroll Lock.</summary>
    ScrollLock = 71,

    /// <summary>Pause.</summary>
    Pause = 72,

    /// <summary>Insert.</summary>
    Insert = 73,

    /// <summary>Home.</summary>
    Home = 74,

    /// <summary>Page Up.</summary>
    PageUp = 75,

    /// <summary>Delete.</summary>
    Delete = 76,

    /// <summary>End.</summary>
    End = 77,

    /// <summary>Page Down.</summary>
    PageDown = 78,

    /// <summary>The right arrow.</summary>
    Right = 79,

    /// <summary>The left arrow.</summary>
    Left = 80,

    /// <summary>The down arrow.</summary>
    Down = 81,

    /// <summary>The up arrow.</summary>
    Up = 82,

    /// <summary>Num Lock.</summary>
    NumLock = 83,

    /// <summary>Divide, on the keypad.</summary>
    KeypadDivide = 84,

    /// <summary>Multiply, on the keypad.</summary>
    KeypadMultiply = 85,

    /// <summary>Minus, on the keypad.</summary>
    KeypadMinus = 86,

    /// <summary>Plus, on the keypad.</summary>
    KeypadPlus = 87,

    /// <summary>Enter, on the keypad.</summary>
    KeypadEnter = 88,

    /// <summary>1, on the keypad.</summary>
    Keypad1 = 89,

    /// <summary>2, on the keypad.</summary>
    Keypad2 = 90,

    /// <summary>3, on the keypad.</summary>
    Keypad3 = 91,

    /// <summary>4, on the keypad.</summary>
    Keypad4 = 92,

    /// <summary>5, on the keypad.</summary>
    Keypad5 = 93,

    /// <summary>6, on the keypad.</summary>
    Keypad6 = 94,

    /// <summary>7, on the keypad.</summary>
    Keypad7 = 95,

    /// <summary>8, on the keypad.</summary>
    Keypad8 = 96,

    /// <summary>9, on the keypad.</summary>
    Keypad9 = 97,

    /// <summary>0, on the keypad.</summary>
    Keypad0 = 98,

    /// <summary>Period, on the keypad.</summary>
    KeypadPeriod = 99,

    /// <summary>Left Ctrl.</summary>
    LeftCtrl = 224,

    /// <summary>Left Shift.</summary>
    LeftShift = 225,

    /// <summary>Left Alt.</summary>
    LeftAlt = 226,

    /// <summary>The left Windows or Command key.</summary>
    LeftSuper = 227,

    /// <summary>Right Ctrl.</summary>
    RightCtrl = 228,

    /// <summary>Right Shift.</summary>
    RightShift = 229,

    /// <summary>Right Alt.</summary>
    RightAlt = 230,

    /// <summary>The right Windows or Command key.</summary>
    RightSuper = 231,
}
