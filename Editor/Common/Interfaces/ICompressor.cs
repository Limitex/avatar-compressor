using UnityEngine;

namespace dev.limitex.avatar.compressor.editor
{
    internal interface ICompressor
    {
        string Name { get; }

        void Compress(GameObject root, bool enableLogging);
    }
}
