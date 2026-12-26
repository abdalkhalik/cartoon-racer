using System.Collections.Generic;
using CartoonRacer;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Leaves out what no material ever asks for: only Medium has an own program for every kind of ground
    /// (<see cref="GroundPrograms"/>).
    /// </summary>
    sealed class GroundVariants : IPreprocessShaders
    {
        static readonly HashSet<string> Kinds = new HashSet<string>
        {
            GroundPrograms.Road, GroundPrograms.Plain, GroundPrograms.Slabs, GroundPrograms.Wild, GroundPrograms.Street
        };

        public int callbackOrder { get { return 0; } }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader.name != "CartoonRacer/GroundReal" && shader.name != "CartoonRacer/SceneryReal") return;
            for (int i = data.Count - 1; i >= 0; i--)
                if (!Needed(data[i].shaderKeywordSet)) data.RemoveAt(i);
        }

        static bool Needed(ShaderKeywordSet set)
        {
            bool kind = false, medium = false;
            foreach (ShaderKeyword word in set.GetShaderKeywords())
            {
                kind |= Kinds.Contains(word.name);
                medium |= word.name == "_CR_MID";
            }
            return medium || !kind;
        }
    }
}
