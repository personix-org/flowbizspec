namespace FlowBizSpec.Sources;

/// <summary>Splits text into lines the same way for every kind of source.</summary>
internal static class TextLines
{
    private static readonly string[] LineEndings = ["\r\n", "\n", "\r"];

    /// <summary>Returns the lines without their endings.</summary>
    public static string[] Split(string text)
    {
        return text.Split(LineEndings, StringSplitOptions.None);
    }
}
