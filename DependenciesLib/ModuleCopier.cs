using System;
using System.Collections.Generic;
using System.IO;
using Dependencies.ClrPh;

namespace Dependencies
{
    public static class ModuleCopier
    {
        public static void CopyModules(string executablePath, string destinationFolder)
        {
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                throw new ArgumentException("Executable path must not be empty", nameof(executablePath));
            }

            if (string.IsNullOrWhiteSpace(destinationFolder))
            {
                throw new ArgumentException("Destination folder must not be empty", nameof(destinationFolder));
            }

            BinaryCache.InitializeBinaryCache(false);
            PE rootPe = BinaryCache.LoadPe(executablePath);
            if (rootPe == null)
            {
                throw new FileNotFoundException("Executable not found", executablePath);
            }

            Directory.CreateDirectory(destinationFolder);

            HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            CopyModuleRecursive(rootPe, rootPe, destinationFolder, visited);
        }

        private static void CopyModuleRecursive(PE rootPe, PE module, string destinationFolder, HashSet<string> visited)
        {
            string path = module.Filepath;
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            if (!visited.Add(path))
            {
                return;
            }

            string dest = Path.Combine(destinationFolder, Path.GetFileName(path));
            File.Copy(path, dest, true);

            foreach (PeImportDll import in module.GetImports())
            {
                Tuple<ModuleSearchStrategy, PE> resolved = BinaryCache.ResolveModule(rootPe, import.Name);
                PE dependency = resolved.Item2;
                if (dependency != null)
                {
                    CopyModuleRecursive(rootPe, dependency, destinationFolder, visited);
                }
            }
        }
    }
}
