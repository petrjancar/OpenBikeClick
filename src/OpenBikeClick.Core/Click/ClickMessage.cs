namespace OpenBikeClick.Core.Click;

/// <summary>A decoded message from a Zwift controller's async (notify) characteristic.</summary>
public abstract record ClickMessage;

/// <summary>Opcode 0x23: the buttons pressed at the time of the message.</summary>
public sealed record ButtonStateMessage(ClickV2Buttons Pressed) : ClickMessage;

/// <summary>Opcode 0x19: battery level in percent.</summary>
public sealed record BatteryMessage(int Percent) : ClickMessage;

/// <summary>Opcode 0x15: idle message without content.</summary>
public sealed record IdleMessage : ClickMessage;

/// <summary>Opcode 0xFF: vendor status or challenge message; content is not interpreted.</summary>
public sealed record VendorMessage(byte SubType) : ClickMessage;

/// <summary>A well-formed message with an opcode this decoder does not interpret.</summary>
public sealed record UnknownMessage(byte Opcode) : ClickMessage;

/// <summary>A message that could not be decoded.</summary>
public sealed record MalformedMessage(string Reason) : ClickMessage;
