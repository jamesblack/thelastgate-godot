using System;
using System.Collections.Generic;
using TheLastGate.Net;

namespace TheLastGate.Saves;

// Read once, while this client has no file of its own.
public interface IImportedData<TSelf> where TSelf : IImportedData<TSelf>
{
    static abstract IReadOnlyList<string> ImportPaths(ServerAddress server);

    static abstract TSelf? Import(ReadOnlySpan<byte> bytes);
}
