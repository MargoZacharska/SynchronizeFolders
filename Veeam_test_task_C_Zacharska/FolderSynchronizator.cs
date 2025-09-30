using Microsoft.Extensions.Logging;
using System.Security.Cryptography;

namespace Veeam_test_task_C_Zacharska
{
    internal interface IFolderSynchronizator
    {
        void SynchronizeFolders(DirectoryInfo sourceDirectory, DirectoryInfo replicaDirectory);
    }

    internal class FolderSynchronizator: IFolderSynchronizator
    {
        private readonly ILogger<IFolderSynchronizator> _logger;

        public FolderSynchronizator(ILogger<IFolderSynchronizator> logger)
        {
            _logger = logger;
        }

        public void SynchronizeFolders(DirectoryInfo sourceDirectory, DirectoryInfo replicaDirectory)
        {
            RemoveFolders(sourceDirectory, replicaDirectory, replicaDirectory);          
            CopyFolders(sourceDirectory, replicaDirectory, sourceDirectory);
        }

        public void CopyFolders(DirectoryInfo sourceDirectory, DirectoryInfo replicaDirectory, DirectoryInfo sourceRoot)
        {
            if (sourceDirectory.Exists)
            {

                foreach (DirectoryInfo dir in sourceDirectory.GetDirectories())
                {
                    var newReplicaDirectoryPath = String.Concat(replicaDirectory.FullName, "\\");
                    Directory.CreateDirectory(String.Concat(newReplicaDirectoryPath, dir.Name));
                    CopyFolders(dir, Directory.CreateDirectory(String.Concat(newReplicaDirectoryPath, dir.Name)), sourceRoot);
                }

                foreach (FileInfo file in sourceDirectory.GetFiles())
                {
                    var replicaFilePath = Path.Combine(replicaDirectory.FullName, file.Name);
                    var sourceFileHash = GetHash(file);
                    var replicaFile = new FileInfo(replicaFilePath);
                    if (replicaFile.Exists)
                    {
                        //check if file need copying - already have same content
                        var replicaFileHash = GetHash(replicaFile);
                        if (!sourceFileHash.SequenceEqual(replicaFileHash))
                        {
                            file.CopyTo(replicaFilePath, true);
                            _logger.LogInformation("Override file: " + file.FullName.Substring(sourceRoot.FullName.Length));
                        }
                    }
                    else
                    {
                        file.CopyTo(replicaFilePath);
                        _logger.LogInformation("Copy file: " + file.FullName.Substring(sourceRoot.FullName.Length));
                    }
                }
            }
        }

        public void RemoveFolders(DirectoryInfo sourceDirectory, DirectoryInfo replicaDirectory, DirectoryInfo replicaRoot)
        {
            foreach (DirectoryInfo replicaDir in replicaDirectory.GetDirectories())
            {
                var sourceDirPath = Path.Combine(sourceDirectory.FullName, replicaDir.Name);
                var sourceDir = new DirectoryInfo(sourceDirPath);
                if (!sourceDir.Exists)
                {
                    replicaDir.Delete(true);
                    _logger.LogInformation("Remove directory: " + replicaDir.FullName.Substring(replicaRoot.FullName.Length));
                    continue;
                }
                RemoveFolders(sourceDir, replicaDir, replicaRoot);
            }

            foreach (FileInfo file in replicaDirectory.GetFiles())
            {
                var sourceFilePath = Path.Combine(sourceDirectory.FullName, file.Name);
                var sourceFile = new FileInfo(sourceFilePath);
                if (!sourceFile.Exists)
                {
                    file.Delete();
                    _logger.LogInformation("Remove file: " + file.FullName.Substring(replicaRoot.FullName.Length));
                }
            }
        }

        private static byte[] GetHash(FileInfo file)
        {
            using (var md5 = MD5.Create())
            {
                using (var stream = file.OpenRead())
                {
                    return md5.ComputeHash(stream);
                }
            }
        }
    }
}
