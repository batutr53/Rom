using System.IO;

namespace BabeMacro.UI.ViewModels;

public sealed class ProfileBackupItemViewModel
{
    public ProfileBackupItemViewModel(string filePath)
    {
        FilePath = filePath;
        var info = new FileInfo(filePath);
        Name = info.Name;
        CreatedAt = info.LastWriteTime;
        SizeBytes = info.Exists ? info.Length : 0;
    }

    public string FilePath { get; }
    public string Name { get; }
    public DateTime CreatedAt { get; }
    public long SizeBytes { get; }
    public string CreatedAtText => CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
    public string SizeText => SizeBytes <= 0 ? "-" : $"{SizeBytes / 1024.0:F1} KB";
}
