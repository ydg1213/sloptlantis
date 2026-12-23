namespace Fisola;

/// <summary>얻은 것 등을 화면에 잠깐 알려 주는 곳.</summary>
public interface INoticeBoard
{
    void ShowNotice(string title, string text);
}
