using System.Linq;

namespace Fisola;

/// <summary>누가 무슨 말을 하는지.</summary>
public readonly record struct DialogueLine(string Speaker, string Text)
{
    /// <summary>"이름|대사"로 적힌 글을 읽는다. 이름을 적지 않으면 speaker가 하는 말이다.</summary>
    public static DialogueLine[] Read(string[] lines, string speaker) => lines.Select(line =>
    {
        int bar = line.IndexOf('|');
        return bar < 0 ? new DialogueLine(speaker, line) : new DialogueLine(line[..bar], line[(bar + 1)..]);
    }).ToArray();
}
