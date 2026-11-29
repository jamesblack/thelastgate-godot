using System;

namespace TheLastGate.Saves;

public interface IServerData<TSelf> where TSelf : IServerData<TSelf>
{
    static abstract string FilePrefix { get; }

    bool Changed { get; }

    static abstract TSelf Empty();

    // Null when the bytes can't be read, so the file is set aside.
    static abstract TSelf? FromBytes(ReadOnlySpan<byte> bytes);

    void ClearChanged();

    byte[] ToBytes();
}
