using System;
using System.Collections.Generic;
using TheLastGate.Net;

namespace TheLastGate.Saves;

// The older file holds many characters, so it is brought in whole, keyed by character number.
public interface ICharacterImport<TSelf> where TSelf : ICharacterData<TSelf>
{
    static abstract IReadOnlyList<string> ImportPaths(ServerAddress server);

    static abstract IReadOnlyDictionary<uint, TSelf> ImportAll(ReadOnlySpan<byte> bytes);
}
