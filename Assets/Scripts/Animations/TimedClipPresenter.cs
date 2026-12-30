using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Skybreak.Presentation
{
    // Manual graph time keeps combat markers aligned with the actual animation, including slow frames.
    public sealed class TimedClipPresenter : MonoBehaviour
    {
        public Animator animator;
        public AnimationClip[] clips;
        PlayableGraph graph;
        AnimationClipPlayable playable;
        AnimationClip current;
        bool loop;
        // A new clip starts from wherever the body was, instead of snapping to its first frame.
        public float blendSeconds = .16f;
        /// <summary>Playback speed of the current clip; back to 1 whenever a new clip starts.</summary>
        public float Rate { get; set; } = 1;
        Transform[] blendBones; Vector3[] fromPosition; Quaternion[] fromRotation;
        float blend = 1;
        public float TimeInClip { get; private set; }
        public float Duration => current != null ? current.length : 0;
        public string CurrentClip => current != null ? current.name : "";
        // Presentation offsets must be removed before evaluating or replacing the animation pose.
        public event System.Action BeforePoseEvaluation;
        public void Play(string suffix, bool looping = false)
        {
            AnimationClip selected = null;
            foreach (var clip in clips) if (clip != null && clip.name.EndsWith(suffix)) { selected = clip; break; }
            if (selected == null) { Debug.LogError("Missing boss animation: " + suffix, this); return; }
            BeforePoseEvaluation?.Invoke();
            RememberPose();
            if (graph.IsValid()) graph.Destroy();
            current = selected; Rate = 1; loop = looping; TimeInClip = 0;
            graph = PlayableGraph.Create("Rift Warden animation"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            playable = AnimationClipPlayable.Create(graph, selected); playable.SetApplyFootIK(false);
            var output = AnimationPlayableOutput.Create(graph, "Boss pose", animator); output.SetSourcePlayable(playable);
            animator.applyRootMotion = false; graph.Play(); graph.Evaluate(0); BlendPose();
        }
        void RememberPose()
        {
            blend = 1; if (current == null || animator == null || blendSeconds <= 0) return;
            if (blendBones == null)
            {
                var found = new System.Collections.Generic.List<Transform>();
                foreach (var t in animator.GetComponentsInChildren<Transform>(true)) if (t != animator.transform && t.GetComponent<Renderer>() == null && t.GetComponent<Collider>() == null) found.Add(t);
                blendBones = found.ToArray(); fromPosition = new Vector3[blendBones.Length]; fromRotation = new Quaternion[blendBones.Length];
            }
            for (int i = 0; i < blendBones.Length; i++) { fromPosition[i] = blendBones[i].localPosition; fromRotation[i] = blendBones[i].localRotation; }
            blend = 0;
        }
        void BlendPose()
        {
            if (blend >= 1 || blendBones == null) return;
            float k = Mathf.SmoothStep(0, 1, blend);
            for (int i = 0; i < blendBones.Length; i++)
            {
                if (blendBones[i] == null) continue;
                blendBones[i].localPosition = Vector3.Lerp(fromPosition[i], blendBones[i].localPosition, k);
                blendBones[i].localRotation = Quaternion.Slerp(fromRotation[i], blendBones[i].localRotation, k);
            }
        }
        public void Advance(float dt)
        {
            if (!graph.IsValid() || current == null) return;
            BeforePoseEvaluation?.Invoke();
            TimeInClip += dt * Rate; blend = Mathf.Min(1, blend + dt / Mathf.Max(.01f, blendSeconds));
            playable.SetTime(loop ? TimeInClip % current.length : Mathf.Min(TimeInClip, current.length));
            graph.Evaluate(0); BlendPose();
        }
        public void Seek(float seconds)
        {
            if (!graph.IsValid() || current == null) return;
            BeforePoseEvaluation?.Invoke();
            blend = 1; TimeInClip = Mathf.Clamp(seconds, 0, current.length);
            playable.SetTime(TimeInClip); graph.Evaluate(0);
        }
        void OnDisable() { BeforePoseEvaluation?.Invoke(); if (graph.IsValid()) graph.Destroy(); }
    }
}
