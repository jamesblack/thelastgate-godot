using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Godot;
using TheLastGate.Net;

namespace TheLastGate.Saves;

public sealed class ServerFile<T> where T : class, IServerData<T>
{
    private static readonly MethodInfo ImportMethod =
        typeof(ServerFileImports).GetMethod(nameof(ServerFileImports.Import))!;

    private readonly SavedPath path;
    private readonly bool unopenable;
    private bool imported;

    public ServerFile(ServerAddress server)
    {
        path = new SavedPath(T.FilePrefix, server);
        switch (path.TryRead(out var bytes))
        {
            case SavedRead.Missing:
                var (fromImport, importUnopenable) = Imported(server);
                unopenable = importUnopenable;
                imported = fromImport != null;
                Data = fromImport ?? T.Empty();
                break;
            case SavedRead.Unopenable:
                unopenable = true;
                Data = T.Empty();
                break;
            case SavedRead.Read:
                if (T.FromBytes(bytes) is { } read)
                {
                    Data = read;
                }
                else
                {
                    WasSetAside = path.SetAside();
                    unopenable = !WasSetAside;
                    Data = T.Empty();
                }

                break;
            default:
                throw new UnreachableException();
        }
    }

    public T Data { get; }

    public bool WasSetAside { get; }

    public string FileName => path.FileName;

    public static bool WriteEmpty(ServerAddress server) =>
        new SavedPath(T.FilePrefix, server).Write(T.Empty().ToBytes());

    public void Save()
    {
        if (!unopenable && (Data.Changed || imported) && path.Write(Data.ToBytes()))
        {
            Data.ClearChanged();
            imported = false;
        }
    }

    // T's import members are static, so they are reached through a method that can name both interfaces.
    private static (T? Data, bool Unopenable) Imported(ServerAddress server) =>
        typeof(T).GetInterfaces()
            .Any(type =>
                type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IImportedData<>))
            ? ((T? Data, bool Unopenable))ImportMethod.MakeGenericMethod(typeof(T)).Invoke(null, [server])!
            : (null, false);
}

internal static class ServerFileImports
{
    // Only the first old file that exists is tried, so a damaged newer file never lets an older one take its place. One
    // that can't be opened turns saving off, so the import is tried again next time instead of lost.
    public static (TData? Data, bool Unopenable) Import<TData>(ServerAddress server)
        where TData : class, IServerData<TData>, IImportedData<TData>
    {
        foreach (var importPath in TData.ImportPaths(server))
        {
            switch (SavedPath.TryRead(importPath, out var bytes))
            {
                case SavedRead.Missing:
                    continue;
                case SavedRead.Unopenable:
                    return (null, true);
                case SavedRead.Read:
                    var imported = TData.Import(bytes);
                    if (imported == null)
                    {
                        GD.PushWarning($"{importPath} couldn't be read, so it wasn't imported");
                    }

                    return (imported, false);
                default:
                    throw new UnreachableException();
            }
        }

        return (null, false);
    }
}
