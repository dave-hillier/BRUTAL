using System.Runtime.InteropServices;
using System.Text;
using Brutal.NativeFileDialogApi;
using Result = Brutal.NativeFileDialogApi.NativeFileDialog.Result;

namespace Brutal.NativeFileDialog.Tests;

/// <summary>
/// Stands in for the nfd library through NativeFileDialog.Api, so the dialog code runs with no native
/// library and no window. It records what the dialog code passed in, hands back paths the way nfd does
/// (memory the caller has to free), and keeps count of what was freed.
/// </summary>
internal static unsafe class FakeNfd
{
    public static Result NextResult;
    public static string[] ReturnPaths = [];

    public static string? DefaultPath;
    public static string? DefaultName;
    public static List<(string Name, string Spec)> Filters = [];

    // Paths and path sets handed to the caller and not yet freed
    public static HashSet<nint> LivePaths = [];
    public static HashSet<nint> LivePathSets = [];

    public static void Install()
    {
        NextResult = Result.Cancel;
        ReturnPaths = [];
        DefaultPath = null;
        DefaultName = null;
        Filters = [];
        LivePaths = [];
        LivePathSets = [];

        NativeFileDialogApi.NativeFileDialog.Api = new NativeFileDialogApi.NativeFileDialog.NativeApi
        {
            OpenDialog = &OpenDialog,
            OpenDialogMultiple = &OpenDialogMultiple,
            PickFolder = &PickFolder,
            PickFolderMultiple = &PickFolderMultiple,
            SaveDialog = &SaveDialog,
            FreePath = &FreePath,
            PathSet_GetCount = &PathSet_GetCount,
            PathSet_GetPath = &PathSet_GetPath,
            PathSet_FreePath = &FreePath,
            PathSet_Free = &PathSet_Free,
        };
    }

    public static void Uninstall()
    {
        NativeFileDialogApi.NativeFileDialog.Api = NativeFileDialogApi.NativeFileDialog.NativeApi.Default;
    }

    private static string? Read(byte* text) => Marshal.PtrToStringUTF8((nint)text);

    private static void RecordFilters(NfdFilterItem* filters, int count)
    {
        for (var i = 0; i < count; i++)
            Filters.Add((Read(filters[i].Name)!, Read(filters[i].Spec)!));
    }

    private static byte* NewPath(string path)
    {
        var bytes = Encoding.UTF8.GetBytes(path);
        var native = (byte*)NativeMemory.Alloc((nuint)bytes.Length + 1);
        bytes.CopyTo(new Span<byte>(native, bytes.Length));
        native[bytes.Length] = 0;
        LivePaths.Add((nint)native);
        return native;
    }

    private static NfdPathSet* NewPathSet()
    {
        var set = (NfdPathSet*)NativeMemory.Alloc(1);
        LivePathSets.Add((nint)set);
        return set;
    }

    private static Result OpenDialog(nuint version, byte** outPath, NfdOpenDialogArgs* args)
    {
        RecordFilters(args->FilterList, args->FilterCount);
        DefaultPath = Read(args->DefaultPath);
        if (NextResult == Result.Okay)
            *outPath = NewPath(ReturnPaths[0]);
        return NextResult;
    }

    private static Result OpenDialogMultiple(nuint version, NfdPathSet** outPaths, NfdOpenDialogArgs* args)
    {
        RecordFilters(args->FilterList, args->FilterCount);
        DefaultPath = Read(args->DefaultPath);
        if (NextResult == Result.Okay)
            *outPaths = NewPathSet();
        return NextResult;
    }

    private static Result PickFolder(nuint version, byte** outPath, NfdPickFolderArgs* args)
    {
        DefaultPath = Read(args->DefaultPath);
        if (NextResult == Result.Okay)
            *outPath = NewPath(ReturnPaths[0]);
        return NextResult;
    }

    private static Result PickFolderMultiple(nuint version, NfdPathSet** outPaths, NfdPickFolderArgs* args)
    {
        DefaultPath = Read(args->DefaultPath);
        if (NextResult == Result.Okay)
            *outPaths = NewPathSet();
        return NextResult;
    }

    private static Result SaveDialog(nuint version, byte** outPath, NfdSaveDialogArgs* args)
    {
        RecordFilters(args->FilterList, args->FilterCount);
        DefaultPath = Read(args->DefaultPath);
        DefaultName = Read(args->DefaultName);
        if (NextResult == Result.Okay)
            *outPath = NewPath(ReturnPaths[0]);
        return NextResult;
    }

    private static void FreePath(byte* path)
    {
        if (LivePaths.Remove((nint)path))
            NativeMemory.Free(path);
    }

    private static Result PathSet_GetCount(NfdPathSet* pathSet, uint* count)
    {
        *count = (uint)ReturnPaths.Length;
        return Result.Okay;
    }

    private static Result PathSet_GetPath(NfdPathSet* pathSet, uint index, byte** outPath)
    {
        *outPath = NewPath(ReturnPaths[index]);
        return Result.Okay;
    }

    private static void PathSet_Free(NfdPathSet* pathSet)
    {
        if (LivePathSets.Remove((nint)pathSet))
            NativeMemory.Free(pathSet);
    }
}
