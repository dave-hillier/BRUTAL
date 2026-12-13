using Brutal.NativeFileDialogApi;
using Nfd = Brutal.NativeFileDialogApi.NativeFileDialog;

namespace Brutal.NativeFileDialog.Tests;

[Collection("FakeNfd")]
public class LongDialogStringsTests : IDisposable
{
    // 271 UTF-8 bytes in 91 characters: more than the folder dialogs' 256-byte scratch buffer
    private static readonly string JapanesePath = "/" + new string('あ', 90);

    // More than the 1024-byte scratch buffer the file and save dialogs share between all their strings
    private static readonly string LongPath = "/" + new string('a', 1100);

    public LongDialogStringsTests() => FakeNfd.Install();

    public void Dispose() => FakeNfd.Uninstall();

    [Fact]
    public void Folder_dialog_passes_on_a_default_path_over_255_bytes()
    {
        Nfd.OpenDialog(new FolderDialogInfo { DefaultPath = JapanesePath }, out _);

        Assert.Equal(JapanesePath, FakeNfd.DefaultPath);
    }

    [Fact]
    public void Multiple_folder_dialog_passes_on_a_default_path_over_255_bytes()
    {
        Nfd.OpenDialog(new MultipleFolderDialogInfo { DefaultPath = JapanesePath }, out _);

        Assert.Equal(JapanesePath, FakeNfd.DefaultPath);
    }

    [Fact]
    public void File_dialog_passes_on_a_default_path_over_1023_bytes()
    {
        FilterItem[] filters = [new() { Name = "Images", Spec = "png,jpg" }];

        Nfd.OpenDialog(new FileDialogInfo { FilterList = filters, DefaultPath = LongPath }, out _);

        Assert.Equal(LongPath, FakeNfd.DefaultPath);
        Assert.Equal([("Images", "png,jpg")], FakeNfd.Filters);
    }

    [Fact]
    public void Multiple_file_dialog_passes_on_a_default_path_over_1023_bytes()
    {
        FilterItem[] filters = [new() { Name = "Images", Spec = "png,jpg" }];

        Nfd.OpenDialog(new MultipleFileDialogInfo { FilterList = filters, DefaultPath = LongPath }, out _);

        Assert.Equal(LongPath, FakeNfd.DefaultPath);
        Assert.Equal([("Images", "png,jpg")], FakeNfd.Filters);
    }

    [Fact]
    public void Save_dialog_passes_on_a_default_path_and_name_that_together_exceed_1023_bytes()
    {
        var path = "/" + new string('a', 700);
        var name = new string('b', 700) + ".txt";

        Nfd.OpenDialog(new SaveFileDialogInfo { DefaultPath = path, DefaultName = name }, out _);

        Assert.Equal(path, FakeNfd.DefaultPath);
        Assert.Equal(name, FakeNfd.DefaultName);
    }
}
