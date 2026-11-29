using System.Text.Json;

namespace TheLastGate.Saves;

public interface ICharacterData<TSelf> where TSelf : ICharacterData<TSelf>
{
    static abstract string FilePrefix { get; }

    bool Changed { get; }

    static abstract TSelf Empty();

    // Repairs what it can and never throws, so one character's damaged entry can't stop the others loading.
    static abstract TSelf FromJson(JsonElement saved);

    void ClearChanged();

    JsonElement ToJson();
}
