using HarmonyLib;
using UnityEngine;

namespace HighlightBombs.HarmonyPatches
{
    [HarmonyPatch(typeof(BombNoteController), "Awake")]
    internal class BombNoteControllerAwakePatch
    {
        private const float OutlineScale = 1.05f;
        private const string ChildName = "HighlightBombsOutline";

        private static void Postfix(BombNoteController __instance)
        {
            AddOutline(__instance);
        }

        internal static void AddOutline(BombNoteController __instance)
        {
            if (Outline.outlineMaterialSource == null)
            {
                return;
            }

            if (__instance.GetComponent<BombOutline>() != null)
            {
                return;
            }

            MeshFilter? best = null;
            foreach (var mf in __instance.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                if (best == null || mf.sharedMesh.vertexCount > best.sharedMesh.vertexCount) best = mf;
            }

            if (best == null)
            {
                Plugin.Log.Warn("No mesh found on bomb " + __instance.name);
                return;
            }

            var go = new GameObject(ChildName);
            go.layer = best.gameObject.layer;
            go.transform.SetParent(best.transform, false);

            go.AddComponent<MeshFilter>().sharedMesh = best.sharedMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var material = Object.Instantiate(Outline.outlineMaterialSource);
            material.SetColor("_OutlineColor", Color.white);
            material.SetFloat("_OutlineWidth", 0f);
            material.SetInt("_OutlineVisibility", 0);
            if (material.HasProperty("_OutlineScale"))
            {
                material.SetFloat("_OutlineScale", OutlineScale);
            }
            else
            {
                go.transform.localScale = Vector3.one * OutlineScale;
            }
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            __instance.gameObject.AddComponent<BombOutline>().Renderer = renderer;
        }
    }

    internal class BombOutline : MonoBehaviour
    {
        public Renderer Renderer = null!;
    }

    [HarmonyPatch(typeof(BombNoteController), nameof(BombNoteController.Init))]
    internal class BombNoteControllerInitPatch
    {
        private static void Postfix(BombNoteController __instance)
        {
            BombNoteControllerAwakePatch.AddOutline(__instance);

            var outline = __instance.GetComponent<BombOutline>();
            if (outline != null) outline.Renderer.enabled = true;
        }
    }

    [HarmonyPatch(typeof(BombNoteController), "NoteDidStartDissolving")]
    internal class BombNoteControllerNoteDidStartDissolvingPatch
    {
        private static void Postfix(BombNoteController __instance)
        {
            var outline = __instance.GetComponent<BombOutline>();
            if (outline != null) outline.Renderer.enabled = false;
        }
    }
}
