using System;

namespace ThreeFingersDragOnWindows.threefingersdrag;

// Detects a double tap with four fingers from reconstructed touchpad frames.
// A "tap" is a run of frames with 4 contacts that lasts between MIN_TAP_DURATION_MS and
// MAX_TAP_DURATION_MS and where no drag started. The end of a run is detected either by a
// frame with fewer contacts or by silence (on hybrid touchpads no report is sent when all
// fingers are lifted).
public class FourFingerDoubleTapDetector {
    public const int MAX_TAP_DURATION_MS = 300; // max duration of a 4-finger tap
    public const int MIN_TAP_DURATION_MS = 20;  // ignore glitchy 1-frame "taps"
    public const int MIN_GAP_MS = 50;           // min time between the end of tap 1 and the start of tap 2
    public const int RELEASE_SILENCE_MS = 35;   // no 4-contact frame for this long => fingers lifted
    public const int COOLDOWN_MS = 500;         // ignore new double taps right after one fired

    private readonly object _gate = new();
    private bool _inRun;
    private long _runStartMs;
    private long _lastFourMs;
    private long _firstTapEndMs = -1;
    private long _lastTriggerMs = -1;
    private int _maxGapMs = 500;
    private bool _dragOccurred;

    public bool InRun{
        get { lock(_gate) return _inRun; }
    }

    // Called for every reconstructed frame with its contact count and frame start time.
    public bool OnFrame(int contactCount, long nowMs, bool isDragging, int maxGapMs){
        lock(_gate){
            _maxGapMs = maxGapMs;
            if(contactCount >= 4){
                if(!_inRun){
                    _inRun = true;
                    _runStartMs = nowMs;
                    _dragOccurred = false;
                }
                _lastFourMs = nowMs;
                if(isDragging) _dragOccurred = true;
                return false;
            }

            if(_inRun) return EndRun(nowMs, isDragging);
            return false;
        }
    }

    // Called while frames may have stopped arriving. Ends the run on silence.
    public bool OnSilence(long nowMs, bool isDragging){
        lock(_gate){
            if(!_inRun) return false;
            if(nowMs - _lastFourMs < RELEASE_SILENCE_MS) return false;
            return EndRun(nowMs, isDragging);
        }
    }

    public void NotifyDragStarted(){
        lock(_gate) _dragOccurred = true;
    }

    public void Reset(){
        lock(_gate){
            _inRun = false;
            _firstTapEndMs = -1;
            _dragOccurred = false;
        }
    }

    private bool EndRun(long endMs, bool isDragging){
        long runStart = _runStartMs;
        long runEnd = _lastFourMs;
        long duration = runEnd - runStart;
        bool wasTap = !isDragging && !_dragOccurred && duration >= MIN_TAP_DURATION_MS && duration <= MAX_TAP_DURATION_MS;
        _inRun = false;
        _dragOccurred = false;

        if(!wasTap){
            _firstTapEndMs = -1;
            return false;
        }

        // Second tap: it must start after MIN_GAP_MS and within maxGap of the end of the first tap.
        if(_firstTapEndMs >= 0){
            long gap = runStart - _firstTapEndMs;
            if(gap >= MIN_GAP_MS && gap <= _maxGapMs){
                _firstTapEndMs = -1;
                if(_lastTriggerMs >= 0 && endMs - _lastTriggerMs < COOLDOWN_MS) return false;
                _lastTriggerMs = endMs;
                return true;
            }
        }

        _firstTapEndMs = runEnd;
        return false;
    }
}
