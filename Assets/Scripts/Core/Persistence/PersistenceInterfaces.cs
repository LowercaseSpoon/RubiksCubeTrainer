namespace RubiksCubeTrainer.Core
{
    public interface IJsonSerializer
    {
        string Serialize<T>(T value);
        T Deserialize<T>(string json);
    }

    public interface IFileStore
    {
        bool Exists(string fileName);
        long GetByteLength(string fileName);
        byte[] ReadBytesLimited(string fileName, int maxBytes);
        void WriteAtomic(string fileName, string content);
        void BackupFile(string sourceFileName, string backupFileName);
        string[] ListFiles(string prefix);
        void DeleteFile(string fileName);
    }
}
