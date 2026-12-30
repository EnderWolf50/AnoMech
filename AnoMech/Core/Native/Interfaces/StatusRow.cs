namespace AnoMech.Core.Native.Interfaces;

// LockMovement: also on for a bind, which the sheet keeps in a column of its own.
// ParamEffect: what the status's param does (MovementSpeed reads it).
public sealed record StatusRow(ushort Id, string Name, bool LockMovement, bool LockActions, bool LockControl, byte MaxStacks, byte ParamEffect,
    bool CanDispel);
