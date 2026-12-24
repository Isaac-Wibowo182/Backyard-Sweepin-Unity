using System;
using System.Collections;
using UnityEngine;

// The clock and the curves that every animation in the game shares, so they all feel related.
public static class GameFeel
{
    // Shaking and big movements make some people feel sick. With this on, things change in
    // place instead. The switch is in the settings.
    public static bool ReducedMotion
    {
        get => PlayerPrefs.GetInt("ReducedMotion", 0) == 1;
        set => PlayerPrefs.SetInt("ReducedMotion", value ? 1 : 0);
    }

    // Real time, so menus also move while the game is paused. One slow frame, like the first
    // one after a scene has loaded, never makes an animation skip ahead.
    public static float Delta => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) * Speed;

    // The game speed from the settings. It makes everything move faster, but not the stopwatch.
    public static float Speed
    {
        get => PlayerPrefs.GetFloat("GameSpeed", 1f);
        set => PlayerPrefs.SetFloat("GameSpeed", value);
    }

    // For small things that appear or leave. Starts fast, so it feels quick.
    public static float EaseOut(float t)
    {
        return 1f - Mathf.Pow(1f - t, 5f);
    }

    // The same, but softer. For things that cross a large part of the screen.
    public static float EaseOutSoft(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    // For things that are already there and turn or move.
    public static float EaseInOut(float t)
    {
        return t < 0.5f ? 8f * t * t * t * t : 1f - Mathf.Pow(2f - 2f * t, 4f) / 2f;
    }

    // The same, but softer. For heavy things, like a door.
    public static float EaseInOutSoft(float t)
    {
        return t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
    }

    // Goes a little too far and comes back. Only for playful things, like a sign that drops in.
    public static float EaseOutBack(float t, float tooFar = 1f)
    {
        float rest = t - 1f;
        return 1f + (tooFar + 1f) * rest * rest * rest + tooFar * rest * rest;
    }

    // Moves a value towards a target that may change at any moment. A higher speed is quicker.
    public static float Follow(float value, float target, float speed)
    {
        float next = Mathf.Lerp(target, value, Mathf.Exp(-speed * Delta));
        return Mathf.Abs(target - next) < 0.001f ? target : next;
    }

    // Waits as long as an animation of this length would take.
    public static IEnumerator Wait(float seconds)
    {
        return Play(seconds, t => { });
    }

    // Calls pose with a number from 0 to 1 in every frame until the time is over. It holds
    // the first pose while it waits for the delay. Start it with StartCoroutine.
    public static IEnumerator Play(float seconds, Action<float> pose, float delay = 0f)
    {
        for (float time = -delay; time < seconds; time += Delta)
        {
            pose(Mathf.Clamp01(time / seconds));
            yield return null;
        }

        pose(1f);
    }
}
