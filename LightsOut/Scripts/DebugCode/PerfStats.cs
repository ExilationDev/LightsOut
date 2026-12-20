using System;
using System.Diagnostics;

namespace LightsOut.Scripts.DebugCode;

public struct PerfBucket
{
    private static readonly double TickToMs = 1000.0 / Stopwatch.Frequency;

    private long _startTicks;
    private double _currentMs;
    private double _sumMs;
    private double _windowPeakMs;
    private int _samples;

    public double AvgMs { get; private set; }
    public double PeakMs { get; private set; }

    public void Begin() => _startTicks = Stopwatch.GetTimestamp();

    public void End() => _currentMs += (Stopwatch.GetTimestamp() - _startTicks) * TickToMs;

    public void CommitSample()
    {
        _sumMs += _currentMs;
        if (_currentMs > _windowPeakMs)
            _windowPeakMs = _currentMs;

        _currentMs = 0;
        _samples++;
    }

    public void PublishAndReset()
    {
        AvgMs = _samples > 0 ? _sumMs / _samples : 0;
        PeakMs = _windowPeakMs;

        _sumMs = 0;
        _windowPeakMs = 0;
        _samples = 0;
    }
}

public static class PerfStats
{
    public static PerfBucket Ai;
    public static PerfBucket Pathfind;
    public static PerfBucket Physics;
    public static PerfBucket Draw;

    public static double Fps { get; private set; }
    public static double AvgRepathsPerUpdate { get; private set; }
    public static double PeakRepathsPerUpdate { get; private set; }
    public static int SnapshotVersion { get; private set; }
    public static int Bodies { get; set; }
    public static int Contacts { get; set; }
    public static int GcGen0 { get; private set; }
    public static int GcGen1 { get; private set; }
    public static int GcGen2 { get; private set; }
    public static double AllocatedMbPerSec { get; private set; }
    public static double SlowestSinglePathMs { get; private set; }

    public static double TotalAvgMs => Ai.AvgMs + Physics.AvgMs + Draw.AvgMs;

    private static readonly double SnapshotIntervalSec = 0.5;
    private static long _windowStartTicks = Stopwatch.GetTimestamp();
    private static int _frameRepaths;
    private static int _sumRepaths;
    private static int _peakRepaths;
    private static int _updateFrames;
    private static int _drawFrames;
    private static int _prevGc0 = GC.CollectionCount(0);
    private static int _prevGc1 = GC.CollectionCount(1);
    private static int _prevGc2 = GC.CollectionCount(2);
    private static long _prevAllocBytes = GC.GetTotalAllocatedBytes(false);
    private static double _windowSlowestPathMs;

    public static void RecordPathQuery() => _frameRepaths++;

    public static void EndUpdate()
    {
        Ai.CommitSample();
        Physics.CommitSample();
        Pathfind.CommitSample();

        _sumRepaths += _frameRepaths;
        if (_frameRepaths > _peakRepaths)
            _peakRepaths = _frameRepaths;

        _frameRepaths = 0;
        _updateFrames++;
    }

    public static void EndDraw()
    {
        Draw.CommitSample();
        _drawFrames++;

        long now = Stopwatch.GetTimestamp();
        double elapsedSec = (now - _windowStartTicks) / (double)Stopwatch.Frequency;
        if (elapsedSec < SnapshotIntervalSec)
            return;

        int g0 = GC.CollectionCount(0);
        int g1 = GC.CollectionCount(1);
        int g2 = GC.CollectionCount(2);
        GcGen0 = g0 - _prevGc0; GcGen1 = g1 - _prevGc1; GcGen2 = g2 - _prevGc2;
        _prevGc0 = g0; _prevGc1 = g1; _prevGc2 = g2;

        long allocNow = GC.GetTotalAllocatedBytes(false);
        AllocatedMbPerSec = (allocNow - _prevAllocBytes) / (1024.0 * 1024.0) / elapsedSec;
        _prevAllocBytes = allocNow;

        SlowestSinglePathMs = _windowSlowestPathMs;
        _windowSlowestPathMs = 0;

        Ai.PublishAndReset();
        Pathfind.PublishAndReset();
        Physics.PublishAndReset();
        Draw.PublishAndReset();

        Fps = _drawFrames / elapsedSec;
        AvgRepathsPerUpdate = _updateFrames > 0 ? (double)_sumRepaths / _updateFrames : 0;
        PeakRepathsPerUpdate = _peakRepaths;

        _sumRepaths = 0;
        _peakRepaths = 0;
        _updateFrames = 0;
        _drawFrames = 0;
        _windowStartTicks = now;
        SnapshotVersion++;
    }

    public static void Reset()
    {
        Ai = default;
        Pathfind = default;
        Physics = default;
        Draw = default;

        Fps = 0;
        AvgRepathsPerUpdate = 0;
        PeakRepathsPerUpdate = 0;
        _frameRepaths = 0;
        _sumRepaths = 0;
        _peakRepaths = 0;
        _updateFrames = 0;
        _drawFrames = 0;
        _windowStartTicks = Stopwatch.GetTimestamp();
        SnapshotVersion++;
    }
}
