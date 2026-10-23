using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Generate a project-owned controller from the existing imported animation subassets.
[InitializeOnLoad]
public static class WolfAnimationSetup
{
    private const string Output = "Assets/Resources/AuroraWolf.controller";
    static WolfAnimationSetup() => EditorApplication.delayCall += EnsureController;

    [MenuItem("Aurora/Prepare Wolf Animations")]
    public static void EnsureController()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall += EnsureController; return; }
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(Output)) return;
        var clips = AssetDatabase.LoadAllAssetsAtPath("Assets/Models/White_Swiss_Shepherd_Inplace_114.fbx")
            .OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
        var walk = clips.FirstOrDefault(c => c.name.Contains("Walk_F_IP"));
        if (!walk) { Debug.LogWarning("Aurora: import the wolf FBX, then run Aurora > Prepare Wolf Animations."); return; }
        var controller = AnimatorController.CreateAnimatorControllerAtPath(Output);
        var machine = controller.layers[0].stateMachine;
        foreach (int number in new[] { 1, 2, 3, 4, 6, 7 })
        {
            var source = clips.FirstOrDefault(c => c.name.Contains("Idle_" + number + "_"));
            if (!source) continue;
            var state = machine.AddState("Idle" + number);
            state.motion = LoopCopy(source, controller);
            if (number == 1) machine.defaultState = state;
        }
        machine.AddState("Walk").motion = LoopCopy(walk, controller);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Aurora: prepared idle variations and forward walking animation.");
    }

    private static AnimationClip LoopCopy(AnimationClip source, AnimatorController controller)
    {
        var clip = Object.Instantiate(source);
        clip.name = source.name;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.AddObjectToAsset(clip, controller);
        return clip;
    }
}
