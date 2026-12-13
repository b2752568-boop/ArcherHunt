using UnityEngine;

namespace ArcherGame.Core
{
    /// <summary>Логи, которые полностью вырезаются из релизной сборки (вместе с вычислением аргументов).</summary>
    public static class Dbg
    {
        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string msg)
        {
            Debug.Log("[Archer] " + msg);
        }
    }
}
