using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace FaceHub.Editor
{
    internal sealed class AvatarSource
    {
        internal readonly SkinnedMeshRenderer[] Meshes;
        internal readonly string[] MeshLabels;
        internal readonly string[] Paths;
        internal AvatarSource(VRCAvatarDescriptor avatar)
        {
            Meshes = avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(m => m.sharedMesh && m.sharedMesh.blendShapeCount > 0)
                .OrderByDescending(m => m.sharedMesh.blendShapeCount).ToArray();
            Paths = Meshes.Select(m => AnimationUtility.CalculateTransformPath(m.transform, avatar.transform)).ToArray();
            MeshLabels = Meshes.Select((m, i) =>
                $"{(Paths[i].Length == 0 ? m.name : Paths[i].Replace("/", " › "))}   ({m.sharedMesh.blendShapeCount})").ToArray();
        }
    }
}
