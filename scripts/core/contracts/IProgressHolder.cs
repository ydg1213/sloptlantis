namespace Fisola;

/// <summary>자기 진행도(위치, 소지품, 능력 등)를 세이브에 적고 다시 읽어 오는 대상.</summary>
public interface IProgressHolder
{
    void WriteProgress(SaveData data);
    void ReadProgress(SaveData data);
}
