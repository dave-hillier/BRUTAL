namespace Brutal.ImGuiApi;

public partial struct ImGuiTextFilter
{
    private static int InputBufSize => 256;

    public unsafe ImGuiTextFilter(ImString defaultFilter = default)
        : this()
    {
        if (!defaultFilter.IsNull())
        {
            fixed (byte* inputBufPtr = InputBuf)
            {
                var target = new Span<byte>(inputBufPtr, InputBufSize);
                var source = defaultFilter.AsSpan();
                // Leave room for the terminator: InputBuf is a C string.
                if (source.Length > InputBufSize - 1)
                    source = source[..(InputBufSize - 1)];
                source.CopyTo(target);
                this.Build();
            }
        }
    }
}
