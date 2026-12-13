using Brutal.NativeFileDialogApi;
using Nfd = Brutal.NativeFileDialogApi.NativeFileDialog;

namespace Brutal.NativeFileDialog.Tests;

[Collection("FakeNfd")]
public class ReturnedPathsFreedTests : IDisposable
{
    public ReturnedPathsFreedTests()
    {
        FakeNfd.Install();
        FakeNfd.NextResult = Nfd.Result.Okay;
    }

    public void Dispose() => FakeNfd.Uninstall();

    [Fact]
    public void Open_file_dialog_frees_the_path_nfd_returned()
    {
        FakeNfd.ReturnPaths = ["/home/me/picture.png"];

        var path = Nfd.OpenDialog(new FileDialogInfo(), out _);

        Assert.Equal("/home/me/picture.png", path);
        Assert.Empty(FakeNfd.LivePaths);
    }

    [Fact]
    public void Save_dialog_frees_the_path_nfd_returned()
    {
        FakeNfd.ReturnPaths = ["/home/me/untitled.txt"];

        var path = Nfd.OpenDialog(new SaveFileDialogInfo(), out _);

        Assert.Equal("/home/me/untitled.txt", path);
        Assert.Empty(FakeNfd.LivePaths);
    }

    [Fact]
    public void Multiple_file_dialog_frees_the_path_set_nfd_returned()
    {
        FakeNfd.ReturnPaths = ["/home/me/a.png", "/home/me/b.png"];

        var paths = Nfd.OpenDialog(new MultipleFileDialogInfo(), out _);

        Assert.Equal(["/home/me/a.png", "/home/me/b.png"], paths);
        Assert.Empty(FakeNfd.LivePaths);
        Assert.Empty(FakeNfd.LivePathSets);
    }

    [Fact]
    public void Multiple_folder_dialog_frees_the_path_set_nfd_returned()
    {
        FakeNfd.ReturnPaths = ["/home/me/a", "/home/me/b"];

        var paths = Nfd.OpenDialog(new MultipleFolderDialogInfo(), out _);

        Assert.Equal(["/home/me/a", "/home/me/b"], paths);
        Assert.Empty(FakeNfd.LivePaths);
        Assert.Empty(FakeNfd.LivePathSets);
    }
}
