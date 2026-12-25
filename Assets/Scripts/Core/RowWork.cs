using System;
using System.Threading.Tasks;

namespace CartoonRacer
{
    /// <summary>
    /// Shares the independent rows of a calculation among the processor cores while a level is built.
    /// A row may read shared data, but it writes only to its own array places and touches neither Unity
    /// objects nor <c>UnityEngine.Random</c>. The result is then the same as from a plain loop, only sooner.
    /// </summary>
    internal static class RowWork
    {
        const int FewRows = 8;

        public static void For(int rows, Action<int> row)
        {
#if !UNITY_WEBGL || UNITY_EDITOR   // browsers have no threads
            if (rows >= FewRows && Environment.ProcessorCount > 1)
            {
                Parallel.For(0, rows, row);
                return;
            }
#endif
            for (int i = 0; i < rows; i++) row(i);
        }
    }
}
