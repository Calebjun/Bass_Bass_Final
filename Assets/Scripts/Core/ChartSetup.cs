using UnityEngine;
using System.Collections.Generic;
using RhythmGame.Core;

public class ChartSetup : MonoBehaviour
{
    [Header("Song Clips (in order, must match MusicLoopController)")]
    public AudioClip[] songClips;

    [Header("BPM (must match your song)")]
    public float bpm = 132f;

    [Header("Difficulty Curve (sensitivity: 0 = more notes, 1 = fewer)")]
    public float earlySensitivity = 0.5f;   // fewer notes at the start
    public float peakSensitivity  = 0.03f;   // most notes at the peak (hardest)
    public float lateSensitivity  = 0.07f;   // eases off after the peak
    [Range(0f, 1f)]
    public float peakPosition     = 0.8f;   // where the peak is (0.8 = clip 4 of 6 = phase 3)

    [Header("References")]
    public NoteSpawner spawner;

    private bool generated = false;

    void Awake()
    {
        GenerateCharts();
    }

    void GenerateCharts()
    {
        if (generated) return;
        generated = true;

        if (songClips == null || songClips.Length == 0)
        {
            Debug.LogWarning("[ChartSetup] No song clips assigned!");
            return;
        }

        // Generate a chart for each clip with a difficulty curve that peaks then eases off
        List<BarData> allBars = new List<BarData>();

        for (int i = 0; i < songClips.Length; i++)
        {
            // Progress 0→1 across all clips
            float progress = songClips.Length > 1 ? (float)i / (songClips.Length - 1) : 0f;

            // Two-segment lerp: early→peak, then peak→late
            float sens;
            if (progress <= peakPosition)
            {
                float t = peakPosition > 0f ? progress / peakPosition : 1f;
                sens = Mathf.Lerp(earlySensitivity, peakSensitivity, t);
            }
            else
            {
                float t = peakPosition < 1f ? (progress - peakPosition) / (1f - peakPosition) : 1f;
                sens = Mathf.Lerp(peakSensitivity, lateSensitivity, t);
            }

            ChartData clipChart = ChartBuilder.CreateChartFromAudio(songClips[i], bpm, 4, sens);
            if (clipChart?.bars != null)
                allBars.AddRange(clipChart.bars);

            Debug.Log($"[ChartSetup] Clip {i} ({songClips[i]?.name}): sensitivity={sens:F2}, bars={clipChart?.bars?.Length ?? 0}");
        }

        ChartData merged = ScriptableObject.CreateInstance<ChartData>();
        merged.bpm = bpm;
        merged.bars = allBars.ToArray();

        spawner.SetChart(merged);
        Debug.Log($"[ChartSetup] Merged chart: {merged.bars.Length} bars, {CountNotes(merged)} total notes.");
    }

    static int CountNotes(ChartData chart)
    {
        int total = 0;
        if (chart?.bars != null)
            foreach (var bar in chart.bars)
                if (bar != null) total += bar.notes.Count;
        return total;
    }
}